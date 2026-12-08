<#
.SYNOPSIS
    Full backup of the SIGAO database, verified, plus a copy of the uploaded documents.

.DESCRIPTION
    1. BACKUP DATABASE ... WITH CHECKSUM to a dated .bak file (COPY_ONLY: it does not disturb any other backup chain).
    2. RESTORE VERIFYONLY ... WITH CHECKSUM on that file: a backup that cannot be read back fails here, not on the
       day it is needed.
    3. Optional: copies the documents folder (-DocumentsPath) next to the backups. Files are only added or updated
       there, never removed, so a document deleted by mistake stays recoverable.
    4. Optional: removes .bak files older than -RetentionDays.

    The database and the documents belong together (a Documents row points at a file): back both up in the same run.
    The .bak is written by the SQL Server service, so -BackupDir must be a folder its service account can write to.
    Without -BackupDir the instance's default backup folder is used.

    Nothing in the database is modified. Exit code 0 = backup written and verified.

.EXAMPLE
    .\Backup-SigaoDatabase.ps1 -SqlServer '.\SQLEXPRESS01' -Database SIGAO_DB -BackupDir D:\sigao\backups `
        -DocumentsPath D:\sigao\documents -RetentionDays 30

.NOTES
    Schedule it daily (Task Scheduler) under an account that is sysadmin or db_backupoperator on the instance, and
    copy D:\sigao\backups to another machine: a backup on the server's own disk does not survive that disk.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$SqlServer,
    [Parameter(Mandatory)] [string]$Database,
    [string]$BackupDir,
    [string]$DocumentsPath,
    [int]$RetentionDays = 0
)

$ErrorActionPreference = 'Stop'
if ($Database -notmatch '^[A-Za-z0-9_\-]+$') { throw "Database name '$Database' has unexpected characters." }

function Invoke-Sql([string]$query, [string]$db = 'master') {
    # -b: a SQL error becomes a non-zero exit code; -C: trust the server certificate (local instance)
    $out = & sqlcmd -S $SqlServer -E -C -b -d $db -h -1 -W -Q "SET NOCOUNT ON; $query" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $($out -join ' ')" }
    return $out
}

if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd was not found on PATH.' }

$exists = Invoke-Sql "SELECT COUNT(*) FROM sys.databases WHERE name = N'$Database'"
if (([string]$exists).Trim() -ne '1') { throw "Database '$Database' does not exist on $SqlServer." }

# The instance's default folder is a path on the SQL Server machine, which may be another one: it already exists there,
# and this machine neither creates it nor cleans it up (retention and the documents copy need -BackupDir).
$serverDefaultDir = -not $BackupDir
if ($serverDefaultDir) {
    $BackupDir = ([string](Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(4000))")).Trim()
    if (-not $BackupDir) { throw 'The instance has no default backup folder; pass -BackupDir.' }
    if ($DocumentsPath -or $RetentionDays -gt 0) { throw '-DocumentsPath and -RetentionDays need -BackupDir (a folder of this machine the SQL Server service can write to).' }
}
elseif (-not (Test-Path -LiteralPath $BackupDir)) { New-Item -ItemType Directory -Path $BackupDir -Force | Out-Null }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$file = Join-Path $BackupDir "$Database-$stamp.bak"
$fileSql = $file.Replace("'", "''")

Write-Host "Backing up [$Database] on $SqlServer to $file"
Invoke-Sql "BACKUP DATABASE [$Database] TO DISK = N'$fileSql' WITH COPY_ONLY, CHECKSUM, INIT, NAME = N'SIGAO full backup $stamp'" | Out-Null

Write-Host 'Verifying the backup file (RESTORE VERIFYONLY WITH CHECKSUM)'
Invoke-Sql "RESTORE VERIFYONLY FROM DISK = N'$fileSql' WITH CHECKSUM" | Out-Null

$migration = ([string](Invoke-Sql "SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC" $Database)).Trim()
Write-Host "Backup verified. Schema version (last migration): $migration"

if ($DocumentsPath) {
    if (-not (Test-Path -LiteralPath $DocumentsPath)) { throw "Documents folder '$DocumentsPath' does not exist." }
    $target = Join-Path $BackupDir 'documents'
    Write-Host "Copying documents from $DocumentsPath to $target (additive: nothing is removed from the copy)"
    & robocopy $DocumentsPath $target /E /COPY:DAT /R:2 /W:5 /NP /NFL /NDL /NJH | Out-Null
    # robocopy: 0-7 are success codes (files copied, extra files present...), 8 and above are failures
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit code $LASTEXITCODE." }
    $global:LASTEXITCODE = 0
}

if ($RetentionDays -gt 0) {
    $limit = (Get-Date).AddDays(-$RetentionDays)
    Get-ChildItem -LiteralPath $BackupDir -Filter "$Database-*.bak" -File |
        Where-Object { $_.LastWriteTime -lt $limit -and $_.FullName -ne $file } |
        ForEach-Object { Write-Host "Removing backup older than $RetentionDays days: $($_.Name)"; Remove-Item -LiteralPath $_.FullName -Force }
}

Write-Host "Done: $file"
Write-Output $file
