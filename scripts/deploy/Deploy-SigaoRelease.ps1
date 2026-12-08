<#
.SYNOPSIS
    Installs a SIGAO release package on a server prepared by Install-SigaoServer.ps1, or rolls back to the previous one.

.DESCRIPTION
    Release (stops at the first failing step):
      1. unpacks the package into <InstallRoot>\releases\<version>
      2. backs up the database and the documents (Backup-SigaoDatabase.ps1), unless -SkipBackup
      3. lists the pending migrations (--migrate --dry-run) and stops if document files of the database are missing
      4. stops SigaoWeb then SigaoApi
      5. applies the migrations (--migrate), under the account running this script (it must be allowed to change the
         schema: sysadmin or db_owner on the database)
      6. points <InstallRoot>\current at the new release, starts the API then the web server, and checks
         /health/ready and /api/health?deep=1
    Rollback (-Rollback): points current back at the previous release and restarts. The database is not touched:
    see Docs/DEPLOYMENT.md section 6 when the release changed existing columns.

.EXAMPLE
    .\Deploy-SigaoRelease.ps1 -Package C:\temp\sigao-20261130-1200-api.abc123-web.def456.zip
    .\Deploy-SigaoRelease.ps1 -Rollback
#>
[CmdletBinding(DefaultParameterSetName = 'Release')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Release')] [string]$Package,
    [Parameter(Mandatory, ParameterSetName = 'Rollback')] [switch]$Rollback,
    [string]$InstallRoot,
    [Parameter(ParameterSetName = 'Release')] [switch]$SkipBackup,
    # Migrate even when documents of the database are not in <InstallRoot>\documents (their versions get no SHA-256)
    [Parameter(ParameterSetName = 'Release')] [switch]$AllowMissingDocuments,
    [int]$BackupRetentionDays = 30
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'SigaoDeploy.psm1') -Force
Assert-Administrator

if (-not $InstallRoot) { $InstallRoot = if (Test-Path 'D:\sigao\config\deploy.json') { 'D:\sigao' } else { 'C:\sigao' } }
$config = Get-SigaoDeployConfig $InstallRoot
$releases = Join-Path $InstallRoot 'releases'
$previousFile = Join-Path $InstallRoot 'config\previous-release.txt'

function Complete-Switch([string]$releaseDir) {
    $version = (Get-Content -LiteralPath (Join-Path $releaseDir 'VERSION') -ErrorAction SilentlyContinue | Select-Object -First 1)
    if (-not $version) { $version = Split-Path -Leaf $releaseDir }
    Set-CurrentRelease $InstallRoot $releaseDir
    Set-ServiceEnvironment $ApiService (Get-ApiEnvironment $config $version)
    Write-WebServiceXml $config $version
    Write-Step "Starting release $version"
    if (-not (Start-SigaoServices $config)) {
        Write-Host ''
        Write-Host 'The release did not pass its health checks.' -ForegroundColor Red
        Write-Host "  Logs: $InstallRoot\logs\api (API, JSON lines) and $InstallRoot\logs\web (web server)."
        Write-Host '  Event Viewer > Windows Logs > Application/System for a service that does not start at all.'
        Write-Host '  Back to the previous release: .\Deploy-SigaoRelease.ps1 -Rollback'
        exit 1
    }
    Write-Host "Release $version is running." -ForegroundColor Green
}

# ---- Rollback ------------------------------------------------------------------------------------------------------
if ($Rollback) {
    $previous = if (Test-Path -LiteralPath $previousFile) { (Get-Content -LiteralPath $previousFile | Select-Object -First 1) } else { $null }
    if (-not $previous -or -not (Test-Path -LiteralPath $previous)) { throw 'No previous release is recorded: nothing to roll back to.' }
    $current = Get-CurrentRelease $InstallRoot
    Write-Step "Rolling back from $current to $previous (the database is not changed)"
    Stop-SigaoServices
    if ($current) { Set-Content -LiteralPath $previousFile -Value $current }
    Complete-Switch $previous
    exit 0
}

# ---- 1. Unpack -----------------------------------------------------------------------------------------------------
Write-Step "Unpacking $Package"
$staging = Join-Path $releases ('_incoming-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
if ((Get-Item -LiteralPath $Package).PSIsContainer) {
    & robocopy $Package $staging /E /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying $Package failed." }
} else {
    Expand-Archive -LiteralPath $Package -DestinationPath $staging
}
$version = (Get-Content -LiteralPath (Join-Path $staging 'VERSION') -ErrorAction SilentlyContinue | Select-Object -First 1)
if (-not $version) { Remove-Item $staging -Recurse -Force; throw 'The package has no VERSION file: build it with Build-SigaoRelease.ps1.' }
foreach ($required in 'api\sigao.api.exe', 'web\server.js') {
    if (-not (Test-Path -LiteralPath (Join-Path $staging $required))) { Remove-Item $staging -Recurse -Force; throw "The package has no $required." }
}
$releaseDir = Join-Path $releases $version.Trim()
$current = Get-CurrentRelease $InstallRoot
if (Test-Path -LiteralPath $releaseDir) {
    Remove-Item $staging -Recurse -Force
    if ($current -and ((Resolve-Path $current).Path -eq (Resolve-Path $releaseDir).Path)) { throw "Release $version is already the running one." }
    throw "$releaseDir already exists: remove it, or build the package again with another version."
}
Rename-Item -LiteralPath $staging -NewName (Split-Path -Leaf $releaseDir)
Write-Host "    release $version in $releaseDir"
# The web server writes its image cache (next/image) under its build folder; the rest of the release stays read-only.
$webCache = Join-Path $releaseDir 'web\.next-release\cache'
New-Item -ItemType Directory -Path $webCache -Force | Out-Null
& icacls $webCache /grant "NT SERVICE\${WebService}:(OI)(CI)M" /Q | Out-Null
if ($LASTEXITCODE -ne 0) { throw "icacls failed on $webCache." }

# ---- 2. Backup -----------------------------------------------------------------------------------------------------
if (-not $SkipBackup) {
    Write-Step 'Backing up the database and the documents'
    $backupScript = Join-Path $releaseDir 'scripts\Backup-SigaoDatabase.ps1'
    $backups = Join-Path $InstallRoot 'backups'
    $documents = Join-Path $InstallRoot 'documents'
    if (Test-SqlServerLocal $config.SqlServer) {
        & $backupScript -SqlServer $config.SqlServer -Database $config.Database `
            -BackupDir $backups -DocumentsPath $documents -RetentionDays $BackupRetentionDays
    } else {
        # The DB server writes the .bak on its own disks: its default backup folder, left to its DBA's retention.
        # Needs BACKUP DATABASE (db_owner) and, for the verification, CREATE ANY DATABASE for the account running this.
        & $backupScript -SqlServer $config.SqlServer -Database $config.Database
        $copy = Join-Path $backups 'documents'
        Write-Host "    copying documents from $documents to $copy (additive)"
        & robocopy $documents $copy /E /COPY:DAT /R:2 /W:5 /NP /NFL /NDL /NJH /NJS | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Copying the documents failed (robocopy $LASTEXITCODE)." }
        $global:LASTEXITCODE = 0
    }
}

# ---- 3. Pending migrations -----------------------------------------------------------------------------------------
$apiDir = Join-Path $releaseDir 'api'
Write-Step 'Pending migrations (dry run)'
if ((Invoke-SigaoApiCommand $config $apiDir @('--migrate', '--dry-run')) -ne 0) {
    throw 'The dry run failed (see above): nothing was stopped or changed.'
}
# Documents uploaded before versioning get their SHA-256 during the migration, once and for all: their files must be in
# place first (an existing database moved to this server: copy the contents of its old uploads\documents folder).
if ((@(Get-SigaoLastApiOutput) -match 'not found in the document storage') -and -not $AllowMissingDocuments) {
    throw ("Document files of the database are missing from $InstallRoot\documents (see the warning above): nothing was " +
        'stopped or changed. Copy them in place and deploy again, or add -AllowMissingDocuments to go on without them.')
}

# ---- 4. Stop -------------------------------------------------------------------------------------------------------
Write-Step 'Stopping the services'
Stop-SigaoServices

# ---- 5. Migrate ----------------------------------------------------------------------------------------------------
Write-Step 'Applying the migrations'
if ((Invoke-SigaoApiCommand $config $apiDir @('--migrate')) -ne 0) {
    Write-Host 'Migration failed: the previous release is started again on the database as it is now.' -ForegroundColor Red
    Write-Host 'If a migration was applied before the failing one, compare with the backup before going on (Docs/DEPLOYMENT.md section 6).'
    if ($current) { [void](Start-SigaoServices $config) }
    exit 1
}

# ---- 6. Switch and start -------------------------------------------------------------------------------------------
if ($current) { Set-Content -LiteralPath $previousFile -Value $current }
Complete-Switch $releaseDir

# ---- Old releases --------------------------------------------------------------------------------------------------
$keep = [int]$config.KeepReleases
$previous = if (Test-Path -LiteralPath $previousFile) { (Get-Content -LiteralPath $previousFile | Select-Object -First 1) } else { '' }
Get-ChildItem -LiteralPath $releases -Directory | Where-Object { $_.Name -notlike '_incoming-*' } |
    Sort-Object CreationTime -Descending | Select-Object -Skip $keep |
    Where-Object { $_.FullName -ne $releaseDir -and $_.FullName -ne $previous } |
    ForEach-Object { Write-Host "    removing old release $($_.Name)"; Remove-Item -LiteralPath $_.FullName -Recurse -Force }

Write-Host ''
Write-Host "Check from a workstation: $($config.PublicUrl)/api/health?deep=1, then sign in and open a dossier and a document."
