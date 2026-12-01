<#
.SYNOPSIS
    Builds a SIGAO release package (API + web) for a Windows Server, on the build or development machine.

.DESCRIPTION
    Output: <OutDir>\sigao-<version>\ and sigao-<version>.zip, holding
      api\      dotnet publish -c Release (framework-dependent: the server needs the ASP.NET Core 10 Hosting Bundle)
      web\      Next.js standalone server (server.js + the node_modules it needs, static files, public\)
      scripts\  the deployment and backup scripts
      VERSION
    Copy the zip to the server and run scripts\Deploy-SigaoRelease.ps1 from it (Docs/DEPLOYMENT-WINDOWS-SERVER.md).

    The web build goes to SIGAO-3\.next-release, so it does not disturb a running dev server (.next).
    API_URL is written into the web build: it must be the address the API listens on, on the server
    (default http://127.0.0.1:5010/api, what Install-SigaoServer.ps1 sets up).

.EXAMPLE
    .\Build-SigaoRelease.ps1
    .\Build-SigaoRelease.ps1 -Version 1.4.0 -OutDir D:\releases -CleanInstall
#>
[CmdletBinding()]
param(
    [string]$Version,
    [string]$OutDir,
    [string]$WebRepo,
    [string]$ApiUrl = 'http://127.0.0.1:5010/api',
    # npm ci before the build (exact lockfile versions). Deletes and reinstalls SIGAO-3\node_modules.
    [switch]$CleanInstall,
    [switch]$NoZip
)

$ErrorActionPreference = 'Stop'

# Native tools (dotnet, npm, node) write warnings to stderr. Under 'Stop', Windows PowerShell 5.1 turns each stderr line
# into a terminating error as soon as the output is redirected (CI, a log file, `*>&1`): run them under 'Continue' and
# judge them by their exit code only.
function Invoke-Native([scriptblock]$Command) {
    $saved = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $Command } finally { $ErrorActionPreference = $saved }
}
$apiRepo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $WebRepo) { $WebRepo = Join-Path (Split-Path -Parent $apiRepo) 'SIGAO-3' }
$WebRepo = (Resolve-Path $WebRepo).Path
if (-not $OutDir) { $OutDir = Join-Path (Split-Path -Parent $apiRepo) 'release' }

foreach ($tool in 'dotnet', 'node', 'npm') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "$tool not found on PATH." }
}

function Get-GitShort([string]$repo) {
    $sha = & git -C $repo rev-parse --short HEAD 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $sha) { return 'nogit' }
    $dirty = & git -C $repo status --porcelain 2>$null
    if ($dirty) { $sha += '-dirty' }
    return $sha
}
if (-not $Version) {
    $Version = '{0}-api.{1}-web.{2}' -f (Get-Date -Format 'yyyyMMdd-HHmm'), (Get-GitShort $apiRepo), (Get-GitShort $WebRepo)
}
if ($Version -notmatch '^[A-Za-z0-9._\-]+$') { throw "Version '$Version' may only hold letters, digits, '.', '_' and '-'." }

$package = Join-Path $OutDir "sigao-$Version"
if (Test-Path -LiteralPath $package) { throw "$package already exists." }
New-Item -ItemType Directory -Path $package -Force | Out-Null
Write-Host "Release $Version -> $package" -ForegroundColor Green

# ---- API -----------------------------------------------------------------------------------------------------------
Write-Host '==> Publishing the API' -ForegroundColor Cyan
Invoke-Native { dotnet publish (Join-Path $apiRepo 'sigao.api.csproj') -c Release -r win-x64 --self-contained false `
    -o (Join-Path $package 'api') }
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
# Development-only and machine-specific files must not travel with the release
Get-ChildItem (Join-Path $package 'api') -Filter 'appsettings.*.json' | Remove-Item -Force
foreach ($dir in 'logs', 'uploads') { Remove-Item (Join-Path $package "api\$dir") -Recurse -Force -ErrorAction SilentlyContinue }

# Reference data (directions, divisions) as an upsert script, for the first deployment (Import-SigaoReferenceData.ps1).
# The generator reads Data\SeedData\*.csv under the working folder and writes seed_data.sql there: run it in a scratch
# folder so the repository stays clean.
Write-Host '==> Generating the reference data script' -ForegroundColor Cyan
$seedWork = Join-Path ([IO.Path]::GetTempPath()) ('sigao-seed-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Path (Join-Path $seedWork 'Data\SeedData') -Force | Out-Null
Copy-Item (Join-Path $apiRepo 'Data\SeedData\*.csv') (Join-Path $seedWork 'Data\SeedData')
Push-Location $seedWork
try {
    Invoke-Native { & (Join-Path $package 'api\sigao.api.exe') --generate-seed-sql | Out-Null }
    if ($LASTEXITCODE -ne 0) { throw 'Generating the reference data script failed.' }
    $seedSql = Join-Path $seedWork 'Data\SeedData\seed_data.sql'
} finally { Pop-Location }

# ---- Web -----------------------------------------------------------------------------------------------------------
Write-Host "==> Building the web app (API_URL=$ApiUrl)" -ForegroundColor Cyan
Push-Location $WebRepo
try {
    if ($CleanInstall -or -not (Test-Path 'node_modules')) {
        Invoke-Native { npm ci }
        if ($LASTEXITCODE -ne 0) { throw 'npm ci failed.' }
    }
    $saved = @{}
    $vars = @{ NEXT_OUTPUT = 'standalone'; NEXT_DIST_DIR = '.next-release'; API_URL = $ApiUrl; NEXT_TELEMETRY_DISABLED = '1'; NODE_ENV = 'production' }
    foreach ($k in $vars.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $vars[$k]) }
    try {
        Remove-Item '.next-release' -Recurse -Force -ErrorAction SilentlyContinue
        Invoke-Native { npm run build }
        if ($LASTEXITCODE -ne 0) { throw 'next build failed.' }
    } finally {
        foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) }
    }
} finally { Pop-Location }

$standalone = Join-Path $WebRepo '.next-release\standalone'
if (-not (Test-Path (Join-Path $standalone 'server.js'))) { throw "No server.js in ${standalone}: the standalone build did not run." }
$web = Join-Path $package 'web'
# robocopy: exit codes below 8 are success
& robocopy $standalone $web /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the standalone server failed.' }
& robocopy (Join-Path $WebRepo '.next-release\static') (Join-Path $web '.next-release\static') /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the static files failed.' }
& robocopy (Join-Path $WebRepo 'public') (Join-Path $web 'public') /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying public\ failed.' }
# Local env files must not travel (secrets of the build machine)
Get-ChildItem $web -Filter '.env*' -Force | Remove-Item -Force

# ---- Scripts and version -------------------------------------------------------------------------------------------
$scripts = Join-Path $package 'scripts'
New-Item -ItemType Directory -Path $scripts -Force | Out-Null
Copy-Item (Join-Path $PSScriptRoot '*') $scripts -Recurse -Force
Copy-Item (Join-Path $apiRepo 'scripts\ops\*.ps1') $scripts -Force
Copy-Item -LiteralPath $seedSql (Join-Path $scripts 'reference-data.sql')
Remove-Item -LiteralPath $seedWork -Recurse -Force
Set-Content -LiteralPath (Join-Path $package 'VERSION') -Value $Version -Encoding ASCII
$global:LASTEXITCODE = 0

if (-not $NoZip) {
    Write-Host '==> Zipping' -ForegroundColor Cyan
    $zip = "$package.zip"
    Compress-Archive -Path (Join-Path $package '*') -DestinationPath $zip -CompressionLevel Optimal
    Write-Host "Package: $zip" -ForegroundColor Green
} else {
    Write-Host "Package: $package" -ForegroundColor Green
}
