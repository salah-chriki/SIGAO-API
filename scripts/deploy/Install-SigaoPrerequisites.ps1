<#
.SYNOPSIS
    Installs everything a Windows Server needs before Install-SigaoServer.ps1: IIS, URL Rewrite, ARR, the .NET 10
    Hosting Bundle, Node.js 22 LTS, SQL Server Express, sqlcmd and WinSW.

.DESCRIPTION
    Run once, elevated. Each component already present is skipped, so running it again is safe.

    Order matters and is kept: IIS first, then the Hosting Bundle (it registers the ASP.NET Core module in IIS).

    Server without internet access: run with -DownloadOnly on a machine that has it, copy the download folder to the
    server, then run with -Offline -DownloadDir <that folder> on the server.

    Downloads (into -DownloadDir, default C:\deploy\prereqs):
      rewrite_amd64_en-US.msi        IIS URL Rewrite 2.1
      requestRouter_amd64.msi        IIS Application Request Routing 3.0
      dotnet-hosting-<v>-win.exe     latest .NET 10 Hosting Bundle (SHA-512 checked)
      node-v22.<x>-x64.msi           latest Node.js 22 LTS (SHA-256 checked)
      sqlcmd-amd64.msi               go-sqlcmd (SQL Server 2022 and later no longer install sqlcmd)
      WinSW-x64.exe                  WinSW v2.12.0, the Node.js service wrapper (pass it to Install-SigaoServer.ps1)
      sqlexpress\                    SQL Server Express (Core media) unless -SkipSqlServer

.EXAMPLE
    .\Install-SigaoPrerequisites.ps1
    .\Install-SigaoPrerequisites.ps1 -SkipSqlServer                 # SQL Server already there, or on another machine
    .\Install-SigaoPrerequisites.ps1 -DownloadOnly -DownloadDir E:\sigao-prereqs
    .\Install-SigaoPrerequisites.ps1 -Offline -DownloadDir E:\sigao-prereqs
#>
[CmdletBinding()]
param(
    [string]$DownloadDir = 'C:\deploy\prereqs',
    [switch]$DownloadOnly,
    [switch]$Offline,
    [switch]$SkipSqlServer,
    [string]$SqlInstanceName = 'SQLEXPRESS',
    # Windows accounts or groups made sysadmin of the new instance (the deployment scripts need it)
    [string[]]$SqlSysAdmins = @('BUILTIN\Administrators'),
    # Microsoft's link to the current SQL Server Express bootstrapper (SQL Server 2025 Express at the time of writing)
    [string]$SqlExpressBootstrapperUrl = 'https://go.microsoft.com/fwlink/p/?linkid=2216019'
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # Invoke-WebRequest is many times slower with the progress bar on PS 5.1
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
Import-Module (Join-Path $PSScriptRoot 'SigaoDeploy.psm1') -Force
if ($DownloadOnly -and $Offline) { throw 'Use -DownloadOnly or -Offline, not both.' }
if (-not $DownloadOnly) { Assert-Administrator }
New-Item -ItemType Directory -Path $DownloadDir -Force | Out-Null

$urlRewriteUrl = 'https://download.microsoft.com/download/1/2/8/128E2E22-C1B9-44A4-BE2A-5859ED1D4592/rewrite_amd64_en-US.msi'
$arrUrl        = 'https://download.microsoft.com/download/E/9/8/E9849D6A-020E-47E4-9FD0-A023E99B54EB/requestRouter_amd64.msi'
$winswUrl      = 'https://github.com/winsw/winsw/releases/download/v2.12.0/WinSW-x64.exe'
$sqlcmdUrl     = 'https://github.com/microsoft/go-sqlcmd/releases/latest/download/sqlcmd-amd64.msi'

function Get-File([string]$Url, [string]$Name, [string]$Hash, [string]$Algorithm = 'SHA256') {
    $path = Join-Path $DownloadDir $Name
    if (-not (Test-Path -LiteralPath $path)) {
        if ($Offline) { throw "$path is missing: download it with -DownloadOnly on a machine with internet access." }
        Write-Host "    downloading $Name"
        $partial = "$path.partial"
        Invoke-WebRequest -Uri $Url -OutFile $partial -UseBasicParsing
        Move-Item -LiteralPath $partial -Destination $path -Force
    }
    if ($Hash) {
        $actual = (Get-FileHash -LiteralPath $path -Algorithm $Algorithm).Hash
        if ($actual -ne $Hash.ToUpperInvariant()) {
            Remove-Item -LiteralPath $path -Force
            throw "$Name does not have the published $Algorithm checksum: deleted, run the script again."
        }
    }
    return $path
}

# Newest file in the download folder matching a pattern (offline mode: versions are not looked up)
function Find-Downloaded([string]$Pattern) {
    $file = Get-ChildItem -LiteralPath $DownloadDir -Filter $Pattern -File -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | Select-Object -First 1
    if (-not $file) { throw "No $Pattern in ${DownloadDir}: download it with -DownloadOnly on a machine with internet access." }
    return $file.FullName
}

function Install-Msi([string]$Path, [string]$Label) {
    Write-Host "    installing $Label"
    $log = Join-Path $DownloadDir ((Split-Path -Leaf $Path) + '.install.log')
    $p = Start-Process msiexec.exe -ArgumentList @('/i', "`"$Path`"", '/qn', '/norestart', '/l*v', "`"$log`"") -Wait -PassThru
    # 3010: installed, restart required
    if ($p.ExitCode -notin 0, 3010) { throw "$Label setup failed (exit code $($p.ExitCode)); log: $log" }
    if ($p.ExitCode -eq 3010) { $script:RestartNeeded = $true }
}

function Update-SessionPath {
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
}

$script:RestartNeeded = $false

# ---- Downloads -----------------------------------------------------------------------------------------------------
Write-Step "Downloads in $DownloadDir"
$urlRewriteMsi = Get-File $urlRewriteUrl 'rewrite_amd64_en-US.msi'
$arrMsi = Get-File $arrUrl 'requestRouter_amd64.msi'
$winswExe = Get-File $winswUrl 'WinSW-x64.exe'
$sqlcmdMsi = Get-File $sqlcmdUrl 'sqlcmd-amd64.msi'

if ($Offline) {
    $hostingExe = Find-Downloaded 'dotnet-hosting-10.*-win.exe'
    $nodeMsi = Find-Downloaded 'node-v22.*-x64.msi'
} else {
    $meta = Invoke-RestMethod 'https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json' -UseBasicParsing
    $latest = $meta.releases | Where-Object { $_.'release-version' -eq $meta.'latest-release' } | Select-Object -First 1
    $hosting = $latest.'aspnetcore-runtime'.files | Where-Object { $_.name -eq 'dotnet-hosting-win.exe' } | Select-Object -First 1
    if (-not $hosting) { throw 'The .NET 10 Hosting Bundle was not found in the release metadata.' }
    $hostingExe = Get-File $hosting.url (Split-Path -Leaf $hosting.url) $hosting.hash 'SHA512'

    $sums = (Invoke-WebRequest 'https://nodejs.org/dist/latest-v22.x/SHASUMS256.txt' -UseBasicParsing).Content -split "`n"
    $line = $sums | Where-Object { $_ -match '\s(node-v22\.[\d.]+-x64\.msi)$' } | Select-Object -First 1
    if (-not $line) { throw 'The Node.js 22 x64 installer was not found on nodejs.org.' }
    $nodeName = $Matches[1]
    $nodeMsi = Get-File "https://nodejs.org/dist/latest-v22.x/$nodeName" $nodeName ($line -split '\s+')[0]
}

$sqlMediaDir = Join-Path $DownloadDir 'sqlexpress'
if (-not $SkipSqlServer -and -not (Get-ChildItem -LiteralPath $sqlMediaDir -Filter 'SQLEXPR*.exe' -ErrorAction SilentlyContinue)) {
    if ($Offline) { throw "No SQL Server Express media in ${sqlMediaDir}: download it with -DownloadOnly, or pass -SkipSqlServer." }
    $bootstrapper = Get-File $SqlExpressBootstrapperUrl 'SQLEXPR-SSEI.exe'
    Write-Host '    downloading the SQL Server Express media (a few hundred MB)'
    $p = Start-Process $bootstrapper -ArgumentList @('/ACTION=Download', "/MEDIAPATH=`"$sqlMediaDir`"", '/MEDIATYPE=Core', '/QUIET') -Wait -PassThru
    if ($p.ExitCode -ne 0 -or -not (Get-ChildItem -LiteralPath $sqlMediaDir -Filter 'SQLEXPR*.exe' -ErrorAction SilentlyContinue)) {
        throw "The SQL Server Express media download failed (exit code $($p.ExitCode))."
    }
}

if ($DownloadOnly) {
    Write-Host ''
    Write-Host "Downloaded to $DownloadDir. Copy the folder to the server and run:" -ForegroundColor Green
    Write-Host "  .\Install-SigaoPrerequisites.ps1 -Offline -DownloadDir <folder>"
    exit 0
}

# ---- IIS -----------------------------------------------------------------------------------------------------------
Write-Step 'IIS (Web Server role)'
$iisFeatures = 'Web-Server', 'Web-Static-Content', 'Web-Default-Doc', 'Web-Http-Errors', 'Web-Http-Logging',
    'Web-Request-Monitor', 'Web-Filtering', 'Web-Stat-Compression', 'Web-Mgmt-Console', 'Web-Scripting-Tools'
if (Get-Command Install-WindowsFeature -ErrorAction SilentlyContinue) {
    $result = Install-WindowsFeature -Name $iisFeatures
    if (-not $result.Success) { throw 'Installing the IIS role failed.' }
    if ($result.RestartNeeded -eq 'Yes') { $script:RestartNeeded = $true }
} else {
    # Windows 10/11 (test machine): the same pieces as optional features
    $optional = 'IIS-WebServerRole', 'IIS-WebServer', 'IIS-StaticContent', 'IIS-DefaultDocument', 'IIS-HttpErrors',
        'IIS-HttpLogging', 'IIS-RequestMonitor', 'IIS-RequestFiltering', 'IIS-HttpCompressionStatic',
        'IIS-ManagementConsole', 'IIS-ManagementScriptingTools'
    $result = Enable-WindowsOptionalFeature -Online -FeatureName $optional -All -NoRestart
    if ($result.RestartNeeded) { $script:RestartNeeded = $true }
}

Write-Step 'IIS URL Rewrite 2.1'
if (Test-Path "$env:windir\System32\inetsrv\rewrite.dll") { Write-Host '    present' } else { Install-Msi $urlRewriteMsi 'URL Rewrite' }

Write-Step 'IIS Application Request Routing 3.0'
if (Test-Path "$env:ProgramFiles\IIS\Application Request Routing\requestRouter.dll") { Write-Host '    present' } else { Install-Msi $arrMsi 'ARR' }

# ---- .NET 10 Hosting Bundle (after IIS) ----------------------------------------------------------------------------
Write-Step '.NET 10 Hosting Bundle'
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
$hasAspNet10 = (Test-Path $dotnet) -and ((& $dotnet --list-runtimes 2>$null) -match '^Microsoft\.AspNetCore\.App 10\.')
if ($hasAspNet10) { Write-Host '    ASP.NET Core 10 runtime present' } else {
    Write-Host "    installing $(Split-Path -Leaf $hostingExe)"
    $p = Start-Process $hostingExe -ArgumentList '/install', '/quiet', '/norestart' -Wait -PassThru
    if ($p.ExitCode -notin 0, 3010) { throw "The Hosting Bundle setup failed (exit code $($p.ExitCode))." }
    if ($p.ExitCode -eq 3010) { $script:RestartNeeded = $true }
}

# ---- Node.js 22 ----------------------------------------------------------------------------------------------------
Write-Step 'Node.js 22 LTS'
$node = Join-Path $env:ProgramFiles 'nodejs\node.exe'
$nodeOk = (Test-Path $node) -and ([version]((& $node --version).TrimStart('v')) -ge [version]'22.0.0')
if ($nodeOk) { Write-Host "    present ($(& $node --version))" } else { Install-Msi $nodeMsi 'Node.js' }

# ---- sqlcmd --------------------------------------------------------------------------------------------------------
Write-Step 'sqlcmd'
Update-SessionPath
if (Get-Command sqlcmd -ErrorAction SilentlyContinue) { Write-Host '    present' } else { Install-Msi $sqlcmdMsi 'sqlcmd' }

# ---- SQL Server Express --------------------------------------------------------------------------------------------
if (-not $SkipSqlServer) {
    Write-Step "SQL Server Express (instance $SqlInstanceName)"
    if (Get-Service -Name ('MSSQL$' + $SqlInstanceName) -ErrorAction SilentlyContinue) { Write-Host '    present' } else {
        $media = Get-ChildItem -LiteralPath $sqlMediaDir -Filter 'SQLEXPR*.exe' | Select-Object -First 1
        $extracted = Join-Path $sqlMediaDir 'setup'
        if (-not (Test-Path (Join-Path $extracted 'setup.exe'))) {
            Write-Host '    extracting the media'
            $p = Start-Process $media.FullName -ArgumentList '/Q', "/x:`"$extracted`"" -Wait -PassThru
            if ($p.ExitCode -ne 0) { throw "Extracting $($media.Name) failed (exit code $($p.ExitCode))." }
        }
        Write-Host '    installing (several minutes)'
        $admins = ($SqlSysAdmins | ForEach-Object { "`"$_`"" }) -join ' '
        $setupArgs = @('/Q', '/ACTION=Install', '/FEATURES=SQLENGINE', "/INSTANCENAME=$SqlInstanceName",
            "/SQLSYSADMINACCOUNTS=$admins", '/SQLSVCSTARTUPTYPE=Automatic', '/TCPENABLED=0', '/NPENABLED=0',
            '/UPDATEENABLED=0', '/IACCEPTSQLSERVERLICENSETERMS')
        $p = Start-Process (Join-Path $extracted 'setup.exe') -ArgumentList $setupArgs -Wait -PassThru
        if ($p.ExitCode -notin 0, 3010) {
            throw "SQL Server setup failed (exit code $($p.ExitCode)). Log: $env:ProgramFiles\Microsoft SQL Server\*\Setup Bootstrap\Log\Summary.txt"
        }
        if ($p.ExitCode -eq 3010) { $script:RestartNeeded = $true }
    }
}

Write-Host ''
Write-Host 'Prerequisites installed.' -ForegroundColor Green
Write-Host "  WinSW for Install-SigaoServer.ps1: -WinSWPath $winswExe"
if (-not $SkipSqlServer) { Write-Host "  SQL Server for Install-SigaoServer.ps1: -SqlServer '.\$SqlInstanceName'" }
if ($script:RestartNeeded) { Write-Host '  Restart the server before going on (an installer asked for it).' -ForegroundColor Yellow }
Write-Host '  Open a NEW elevated PowerShell so dotnet, node and sqlcmd are on the PATH.'
