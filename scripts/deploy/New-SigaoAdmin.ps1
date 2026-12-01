<#
.SYNOPSIS
    Creates the first Admin account of a new SIGAO database, with a temporary password printed once.

.DESCRIPTION
    Runs `sigao.api.exe --create-admin` from the current release with the production settings. The account must change
    its password at the first sign-in. Refused when the address already has an account or the schema is not current.

.EXAMPLE
    .\New-SigaoAdmin.ps1 -Email admin@example.org -FullName 'Administrateur SIGAO'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$Email,
    [string]$FullName = 'Administrateur SIGAO',
    [string]$InstallRoot
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'SigaoDeploy.psm1') -Force
Assert-Administrator

if (-not $InstallRoot) { $InstallRoot = if (Test-Path 'D:\sigao\config\deploy.json') { 'D:\sigao' } else { 'C:\sigao' } }
$config = Get-SigaoDeployConfig $InstallRoot
$apiDir = Join-Path $InstallRoot 'current\api'
$code = Invoke-SigaoApiCommand $config $apiDir @('--create-admin', "--CreateAdmin:Email=$Email", "--CreateAdmin:FullName=$FullName")
exit $code
