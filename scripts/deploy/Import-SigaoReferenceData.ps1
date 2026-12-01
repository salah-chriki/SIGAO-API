<#
.SYNOPSIS
    Loads the reference data (directions and divisions) into a new SIGAO database, after the first deployment.

.DESCRIPTION
    Runs reference-data.sql (built by Build-SigaoRelease.ps1 from SIGAO-API\Data\SeedData\*.csv) with sqlcmd, under the
    account running this script. The script is an upsert: on a database that already has directions it would overwrite
    the names and abbreviations edited in Administration > Organisation, so it is refused there unless -Force.

.EXAMPLE
    .\Import-SigaoReferenceData.ps1
    .\Import-SigaoReferenceData.ps1 -Force    # re-apply the CSV values over the current ones
#>
[CmdletBinding()]
param(
    [string]$InstallRoot,
    [string]$SqlFile = (Join-Path $PSScriptRoot 'reference-data.sql'),
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'SigaoDeploy.psm1') -Force
Assert-Administrator

if (-not $InstallRoot) { $InstallRoot = if (Test-Path 'D:\sigao\config\deploy.json') { 'D:\sigao' } else { 'C:\sigao' } }
$config = Get-SigaoDeployConfig $InstallRoot
if (-not (Test-Path -LiteralPath $SqlFile)) { throw "$SqlFile not found: it comes with the release package (scripts\reference-data.sql)." }

$tables = ([string](Invoke-Sql $config.SqlServer "SELECT COUNT(*) FROM sys.tables WHERE name IN (N'Directions', N'Divisions')" $config.Database)).Trim()
if ($tables -ne '2') { throw "The Directions and Divisions tables do not exist in $($config.Database): deploy a release first (Deploy-SigaoRelease.ps1)." }
$rows = ([string](Invoke-Sql $config.SqlServer 'SELECT COUNT(*) FROM [Directions]' $config.Database)).Trim()
if ([int]$rows -gt 0 -and -not $Force) {
    throw "$($config.Database) already has $rows directions: nothing loaded. -Force overwrites them with the values of the package."
}

Write-Step "Loading the reference data into $($config.Database)"
# -f 65001: the file is UTF-8 (accented names); -b: stop at the first SQL error (the script is one transaction)
$out = & sqlcmd -S $config.SqlServer -E -C -b -f 65001 -d $config.Database -i $SqlFile 2>&1
if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $($out -join ' ')" }
$counts = Invoke-Sql $config.SqlServer "SELECT CONCAT((SELECT COUNT(*) FROM [Directions]), ' directions, ', (SELECT COUNT(*) FROM [Divisions]), ' divisions')" $config.Database
Write-Host "    $counts" -ForegroundColor Green
