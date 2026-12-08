<#
.SYNOPSIS
    One-time preparation of a Windows Server for SIGAO: folders, server settings, database, Windows services, IIS site.

.DESCRIPTION
    Run once, elevated, from the scripts\ folder of a release package. Safe to run again: what exists is kept
    (the settings file is never overwritten, services and site are updated in place).

    It creates:
      <InstallRoot>\releases\        one folder per release (Deploy-SigaoRelease.ps1 fills it)
      <InstallRoot>\current          junction to the running release
      <InstallRoot>\config\          api.settings.json (secrets; administrators and the API service only), deploy.json
      <InstallRoot>\documents\       uploaded documents
      <InstallRoot>\logs\api, logs\web, backups\, services\, iis\
      Windows service SigaoApi       ASP.NET Core API on 127.0.0.1:<ApiPort>, account NT SERVICE\SigaoApi
      Windows service SigaoWeb       Next.js server on 127.0.0.1:<WebPort> (WinSW wrapper), account NT SERVICE\SigaoWeb
      SQL database + login           NT SERVICE\SigaoApi as db_datareader + db_datawriter (local SQL Server only)
      IIS site SIGAO                 public HTTP(S) site forwarding to the web server (URL Rewrite + ARR)

    Without IIS (-SkipIis -WebListenAddress 0.0.0.0): users reach the web server directly on http://<host>:<WebPort>,
    through a firewall rule for that port. For a server whose IIS already serves something else on port 80.

    Nothing is started: deploy a release next (Deploy-SigaoRelease.ps1).

.EXAMPLE
    .\Install-SigaoServer.ps1 -PublicHostName sigao.example.org -CertificateThumbprint 3F2A... `
        -WinSWPath C:\temp\WinSW-x64.exe -SqlServer '.\SQLEXPRESS' -Database SIGAO_DB

.EXAMPLE
    # No IIS, web server on port 3001 of the network, database on another server (prepared by its DBA)
    .\Install-SigaoServer.ps1 -PublicHostName 192.168.4.141 -SkipIis -WebListenAddress 0.0.0.0 -WebPort 3001 `
        -InstallRoot C:\sigao-v2 -WinSWPath C:\deploy\WinSW-x64.exe -SqlServer DBSERVER -Database SIGAO_V2 -SkipDatabase
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$PublicHostName,
    [string]$InstallRoot,
    [string]$SqlServer = '.\SQLEXPRESS',
    [string]$Database = 'SIGAO_DB',
    # Thumbprint of the site's certificate in LocalMachine\My. Without it the site is HTTP only (test servers).
    [string]$CertificateThumbprint,
    # WinSW-x64.exe v2.12.0 (https://github.com/winsw/winsw/releases/tag/v2.12.0). Needed the first time only.
    [string]$WinSWPath,
    [string]$NodePath,
    [int]$ApiPort = 5010,
    [int]$WebPort = 3000,
    # Address the web server listens on. 127.0.0.1 (default): only IIS reaches it. 0.0.0.0: users reach it directly on
    # WebPort, without IIS (needs -SkipIis; HTTP only) and the firewall is opened for that port.
    [string]$WebListenAddress = '127.0.0.1',
    # Who the firewall rule of a directly reached web server admits: Any (default), LocalSubnet, or addresses/ranges
    [string[]]$WebAllowedFrom = @('Any'),
    [switch]$SkipIis,
    [switch]$SkipDatabase
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'SigaoDeploy.psm1') -Force
Assert-Administrator

if (-not $InstallRoot) { $InstallRoot = if (Test-Path 'D:\') { 'D:\sigao' } else { 'C:\sigao' } }
# A folder of something else (an older, hand-made installation) is not taken over: rights and junctions would change
if ((Test-Path -LiteralPath $InstallRoot) -and -not (Test-Path -LiteralPath (Join-Path $InstallRoot 'config\deploy.json')) -and
    @(Get-ChildItem -LiteralPath $InstallRoot -Force).Count -gt 0) {
    throw "$InstallRoot already holds files that are not a SIGAO installation made by this script: pass another -InstallRoot (for example C:\sigao-v2)."
}
$webDirect = @('127.0.0.1', 'localhost', '::1') -notcontains $WebListenAddress
if ($webDirect -and -not $SkipIis) { throw "-WebListenAddress $WebListenAddress serves users without IIS: add -SkipIis (or keep the default 127.0.0.1 behind IIS)." }
if ($webDirect -and $CertificateThumbprint) { throw 'HTTPS needs the IIS site: a directly reached web server is HTTP only. Leave out -CertificateThumbprint, or use IIS.' }
if ($Database -notmatch '^[A-Za-z0-9_\-]+$') { throw "Database name '$Database' has unexpected characters." }
$Cert = $null

# ---- Prerequisites -------------------------------------------------------------------------------------------------
Write-Step 'Checking prerequisites'
$runtimes = & dotnet --list-runtimes 2>$null
if (-not ($runtimes -match '^Microsoft\.AspNetCore\.App 10\.')) {
    throw 'ASP.NET Core 10 runtime not found: install the ".NET 10 Hosting Bundle" (https://dotnet.microsoft.com/download/dotnet/10.0).'
}
if (-not $NodePath) {
    $cmd = Get-Command node -ErrorAction SilentlyContinue
    if (-not $cmd) { throw 'Node.js not found: install Node.js 22 LTS (x64 .msi), or pass -NodePath.' }
    $NodePath = $cmd.Source
}
$nodeVersion = (& $NodePath --version).TrimStart('v')
if ([version]$nodeVersion -lt [version]'20.9.0') { throw "Node.js $nodeVersion is too old: Next.js 16 needs 20.9 or later (22 LTS recommended)." }
if ($NodePath -like "$env:USERPROFILE*") { throw "Node.js is installed in a user profile ($NodePath): install it for all users (the .msi installs to Program Files)." }
if (-not $SkipDatabase -and -not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd not found on PATH (SQL Server command line tools).' }
if ($CertificateThumbprint) {
    $CertificateThumbprint = $CertificateThumbprint -replace '\s', ''
    $Cert = Get-Item "Cert:\LocalMachine\My\$CertificateThumbprint" -ErrorAction SilentlyContinue
    if (-not $Cert) { throw "Certificate $CertificateThumbprint not found in LocalMachine\My." }
}

# ---- Folders and configuration -------------------------------------------------------------------------------------
Write-Step "Folders under $InstallRoot"
foreach ($dir in 'releases', 'config', 'documents', 'logs\api', 'logs\web', 'backups', 'services', 'iis') {
    New-Item -ItemType Directory -Path (Join-Path $InstallRoot $dir) -Force | Out-Null
}

$apiUrl = "http://127.0.0.1:$ApiPort/api"
$scheme = if ($Cert) { 'https' } else { 'http' }
$publicUrl = if ($webDirect) { "http://${PublicHostName}:$WebPort" } else { "${scheme}://$PublicHostName" }
# The previous run's public address: when the host name or the scheme changes (an IP address replaced by a domain
# name, a certificate added), the settings file and the IIS bindings written for the old one are updated below.
$previousHost = $null
$previousUrl = $null
$previousConfigFile = Join-Path $InstallRoot 'config\deploy.json'
if (Test-Path -LiteralPath $previousConfigFile) {
    $previous = Get-Content -LiteralPath $previousConfigFile -Raw | ConvertFrom-Json
    $previousHost = [string]$previous.PublicHostName
    $previousUrl = [string]$previous.PublicUrl
    if ($previousUrl -ne $publicUrl) { Write-Host "    public address changes: $previousUrl -> $publicUrl" -ForegroundColor Yellow }
}
$deployConfig = [ordered]@{
    InstallRoot    = $InstallRoot
    SqlServer      = $SqlServer
    Database       = $Database
    PublicHostName = $PublicHostName
    PublicUrl      = $publicUrl
    ApiPort        = $ApiPort
    WebPort        = $WebPort
    WebListenAddress = $WebListenAddress
    ApiUrl         = $apiUrl
    NodePath       = $NodePath
    KeepReleases   = 5
}
$deployConfig | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $InstallRoot 'config\deploy.json') -Encoding UTF8
$config = Get-SigaoDeployConfig $InstallRoot

$settingsFile = Join-Path $InstallRoot 'config\api.settings.json'
$settingsChanged = $false
if (Test-Path -LiteralPath $settingsFile) {
    # Kept, secrets and hand edits included. Only the settings derived from the public address follow a change of it.
    $settings = Get-Content -LiteralPath $settingsFile -Raw | ConvertFrom-Json
    $changes = Update-PublicAddressSettings $settings $PublicHostName $publicUrl $previousHost $previousUrl
    if ($changes.Count -gt 0) {
        $backup = "$settingsFile.$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
        Copy-Item -LiteralPath $settingsFile -Destination $backup
        $settings | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $settingsFile -Encoding UTF8
        $settingsChanged = $true
        Write-Host "    $settingsFile updated for $publicUrl (previous copy: $(Split-Path -Leaf $backup)):"
        $changes | ForEach-Object { Write-Host "      $_" }
    } else {
        Write-Host "    $settingsFile exists, kept as is"
    }
} else {
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes = New-Object byte[] 48; $rng.GetBytes($bytes); $jwtKey = [Convert]::ToBase64String($bytes)
    $documents = Join-Path $InstallRoot 'documents'
    $settings = [ordered]@{
        ConnectionStrings  = [ordered]@{ DefaultConnection = "Server=$SqlServer;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True" }
        Jwt                = [ordered]@{ SecretKey = $jwtKey }
        AllowedHosts       = "localhost;127.0.0.1;$PublicHostName"
        Frontend           = [ordered]@{ BaseUrl = $publicUrl }
        DocumentManagement = [ordered]@{ StoragePath = $documents; EnableVirusScan = $false }
        FileStorage        = [ordered]@{ StoragePath = $documents }
        Serilog            = [ordered]@{ WriteTo = [ordered]@{ '1' = [ordered]@{ Args = [ordered]@{ path = (Join-Path $InstallRoot 'logs\api\sigao-api-.json') } } } }
        Logging            = [ordered]@{ Security = [ordered]@{ Path = (Join-Path $InstallRoot 'logs\api\security\sigao-security-.json') } }
        Smtp               = [ordered]@{
            Host = 'CHANGE-ME.smtp.relay'; Port = 25; Username = ''; Password = ''
            FromEmail = "noreply@$PublicHostName"; FromName = 'SIGAO'; EnableSsl = $true
        }
    }
    $settings | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $settingsFile -Encoding UTF8
    Write-Host "    $settingsFile written (new JWT key). Edit the Smtp section before going live." -ForegroundColor Yellow
}

# ---- Database ------------------------------------------------------------------------------------------------------
$sqlServiceName = Get-SqlServiceName $SqlServer
$sqlIsLocal = Test-SqlServerLocal $SqlServer
if (-not $SkipDatabase) {
    Write-Step "Database $Database on $SqlServer"
    $exists = ([string](Invoke-Sql $SqlServer "SELECT COUNT(*) FROM sys.databases WHERE name = N'$Database'")).Trim()
    if ($exists -eq '1') { Write-Host '    exists, kept' }
    else { Invoke-Sql $SqlServer "CREATE DATABASE [$Database]" | Out-Null; Write-Host '    created (empty: Deploy-SigaoRelease.ps1 creates the tables)' }
}

# ---- Windows services ----------------------------------------------------------------------------------------------
# On a re-run the services keep the version of the release they run (logs and /health report it)
$runningVersion = 'none'
$currentRelease = Get-CurrentRelease $InstallRoot
if ($currentRelease) {
    $versionFile = Join-Path $currentRelease 'VERSION'
    if (Test-Path -LiteralPath $versionFile) { $runningVersion = (Get-Content -LiteralPath $versionFile | Select-Object -First 1).Trim() }
}
Write-Step "Service $ApiService"
$apiExe = Join-Path $InstallRoot 'current\api\sigao.api.exe'
if (-not (Get-Service -Name $ApiService -ErrorAction SilentlyContinue)) {
    New-Service -Name $ApiService -BinaryPathName "`"$apiExe`"" -DisplayName 'SIGAO API' -StartupType Automatic `
        -Description "SIGAO API (ASP.NET Core). Listens on 127.0.0.1:$ApiPort." | Out-Null
}
& sc.exe config $ApiService obj= "NT SERVICE\$ApiService" start= auto | Out-Null
if ($sqlIsLocal) { & sc.exe config $ApiService depend= $sqlServiceName | Out-Null }
& sc.exe failure $ApiService reset= 86400 actions= restart/5000/restart/10000/restart/60000 | Out-Null
& sc.exe failureflag $ApiService 1 | Out-Null
Set-ServiceEnvironment $ApiService (Get-ApiEnvironment $config $runningVersion)

Write-Step "Service $WebService"
$winswTarget = Join-Path $InstallRoot 'services\SigaoWeb.exe'
if ($WinSWPath) { Copy-Item -LiteralPath $WinSWPath -Destination $winswTarget -Force }
if (-not (Test-Path -LiteralPath $winswTarget)) { throw 'WinSW is needed for the web service: pass -WinSWPath <path to WinSW-x64.exe v2.12.0>.' }
Write-WebServiceXml $config $runningVersion
if (-not (Get-Service -Name $WebService -ErrorAction SilentlyContinue)) {
    & $winswTarget install
    if ($LASTEXITCODE -ne 0) { throw 'WinSW install failed.' }
}
& sc.exe config $WebService obj= "NT SERVICE\$WebService" | Out-Null

# ---- Permissions ---------------------------------------------------------------------------------------------------
Write-Step 'File permissions'
function Grant([string]$path, [string]$who, [string]$rights) {
    & icacls $path /grant "${who}:$rights" /Q | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "icacls failed on $path for $who." }
}
$apiAccount = "NT SERVICE\$ApiService"
$webAccount = "NT SERVICE\$WebService"
foreach ($who in $apiAccount, $webAccount) {
    Grant $InstallRoot $who 'RX'                       # traverse the root only
    Grant (Join-Path $InstallRoot 'releases') $who '(OI)(CI)RX'
}
Grant (Join-Path $InstallRoot 'documents') $apiAccount '(OI)(CI)M'
Grant (Join-Path $InstallRoot 'logs\api') $apiAccount '(OI)(CI)M'
Grant (Join-Path $InstallRoot 'logs\web') $webAccount '(OI)(CI)M'
Grant (Join-Path $InstallRoot 'services') $webAccount '(OI)(CI)RX'
if ($sqlIsLocal) { Grant (Join-Path $InstallRoot 'backups') "NT SERVICE\$sqlServiceName" '(OI)(CI)M' }
# Secrets: administrators (S-1-5-32-544), SYSTEM (S-1-5-18) and the API service only, nothing inherited
& icacls (Join-Path $InstallRoot 'config') /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' "${apiAccount}:(OI)(CI)R" /Q | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'icacls failed on the config folder.' }

# ---- SQL login for the API service ---------------------------------------------------------------------------------
if (-not $sqlIsLocal) {
    # A service running as NT SERVICE\<name> reaches another machine as this computer's account
    $domain = (Get-CimInstance Win32_ComputerSystem).Domain
    $netbios = try { ([ADSI]"LDAP://$domain").Properties['name'][0] } catch { $null }
    if (-not $netbios) { $netbios = $env:USERDOMAIN }
    $computerLogin = "$netbios\$env:COMPUTERNAME`$"
    Write-Step "SQL Server $SqlServer is on another machine"
    Write-Host "    The API service signs in to it as this computer's account, $computerLogin. Its DBA runs, once:" -ForegroundColor Yellow
    Write-Host "      IF SUSER_ID(N'$computerLogin') IS NULL CREATE LOGIN [$computerLogin] FROM WINDOWS;"
    Write-Host "      USE [$Database]; IF USER_ID(N'$computerLogin') IS NULL CREATE USER [$computerLogin] FOR LOGIN [$computerLogin];"
    Write-Host "      ALTER ROLE db_datareader ADD MEMBER [$computerLogin]; ALTER ROLE db_datawriter ADD MEMBER [$computerLogin];"
    Write-Host '    (outside a domain: SQL authentication, User Id/Password in the connection string of the settings file)' -ForegroundColor Yellow
}
if (-not $SkipDatabase) {
    if ($sqlIsLocal) {
        Write-Step "SQL login $apiAccount (db_datareader, db_datawriter)"
        Invoke-Sql $SqlServer "IF SUSER_ID(N'$apiAccount') IS NULL CREATE LOGIN [$apiAccount] FROM WINDOWS" | Out-Null
        Invoke-Sql $SqlServer @"
IF USER_ID(N'$apiAccount') IS NULL CREATE USER [$apiAccount] FOR LOGIN [$apiAccount];
ALTER ROLE db_datareader ADD MEMBER [$apiAccount];
ALTER ROLE db_datawriter ADD MEMBER [$apiAccount];
"@ $Database | Out-Null
    }
}

# ---- Firewall for a directly reached web server --------------------------------------------------------------------
if ($webDirect) {
    $ruleName = "SIGAO Web $WebPort"
    Write-Step "Firewall: TCP $WebPort open to $($WebAllowedFrom -join ', ')"
    Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $WebPort `
        -RemoteAddress $WebAllowedFrom -Program $NodePath -Action Allow | Out-Null
}

# ---- IIS -----------------------------------------------------------------------------------------------------------
if (-not $SkipIis) {
    Write-Step "IIS site SIGAO (${scheme}://$PublicHostName)"
    if (-not (Get-Module -ListAvailable WebAdministration)) { throw 'IIS is not installed (Web Server role with the Management Scripts and Tools).' }
    Import-Module WebAdministration
    if (-not (Test-Path "$env:windir\System32\inetsrv\rewrite.dll")) { throw 'IIS URL Rewrite 2.1 is not installed.' }
    if (-not (Test-Path "$env:ProgramFiles\IIS\Application Request Routing\requestRouter.dll")) { throw 'IIS Application Request Routing 3.0 is not installed.' }

    $apphost = 'MACHINE/WEBROOT/APPHOST'
    # Reverse proxy on, host header kept (Next.js checks the Origin of server actions against it), long uploads,
    # streamed responses. ARR's own client-IP header is renamed: the site's rule sets X-Forwarded-For itself, so a
    # client cannot slip a forged address in front of its real one.
    Set-WebConfigurationProperty -PSPath $apphost -Filter 'system.webServer/proxy' -Name enabled -Value $true
    Set-WebConfigurationProperty -PSPath $apphost -Filter 'system.webServer/proxy' -Name preserveHostHeader -Value $true
    Set-WebConfigurationProperty -PSPath $apphost -Filter 'system.webServer/proxy' -Name timeout -Value '00:05:00'
    Set-WebConfigurationProperty -PSPath $apphost -Filter 'system.webServer/proxy' -Name responseBufferLimit -Value 0
    Set-WebConfigurationProperty -PSPath $apphost -Filter 'system.webServer/proxy' -Name xForwardedForHeaderName -Value 'X-ARR-Client-IP'
    foreach ($var in 'HTTP_X_FORWARDED_FOR', 'HTTP_X_FORWARDED_PROTO') {
        $existing = Get-WebConfiguration -PSPath $apphost -Filter "system.webServer/rewrite/allowedServerVariables/add[@name='$var']"
        if (-not $existing) { Add-WebConfigurationProperty -PSPath $apphost -Filter 'system.webServer/rewrite/allowedServerVariables' -Name '.' -Value @{ name = $var } }
    }

    $redirect = ''
    if ($Cert) {
        $redirect = @'
        <rule name="HTTPS only" stopProcessing="true">
          <match url="(.*)" />
          <conditions><add input="{HTTPS}" pattern="off" /></conditions>
          <action type="Redirect" url="https://{HTTP_HOST}/{R:1}" redirectType="Permanent" />
        </rule>
'@
    }
    $webConfig = @"
<?xml version="1.0" encoding="utf-8"?>
<!-- Written by Install-SigaoServer.ps1: IIS terminates HTTP(S) and forwards everything to the SIGAO web server. -->
<configuration>
  <system.webServer>
    <rewrite>
      <rules>
$redirect        <rule name="SIGAO web" stopProcessing="true">
          <match url="(.*)" />
          <serverVariables>
            <set name="HTTP_X_FORWARDED_FOR" value="{REMOTE_ADDR}" />
            <set name="HTTP_X_FORWARDED_PROTO" value="$scheme" />
          </serverVariables>
          <action type="Rewrite" url="http://127.0.0.1:$WebPort{UNENCODED_URL}" appendQueryString="false" />
        </rule>
      </rules>
    </rewrite>
    <security>
      <requestFiltering removeServerHeader="true" allowDoubleEscaping="true">
        <!-- 100 MB, the API's own limit (Server:MaxRequestBodyBytes) -->
        <requestLimits maxAllowedContentLength="104857600" />
      </requestFiltering>
    </security>
    <httpProtocol>
      <customHeaders>
        <remove name="X-Powered-By" />
      </customHeaders>
    </httpProtocol>
  </system.webServer>
</configuration>
"@
    Set-Content -LiteralPath (Join-Path $InstallRoot 'iis\web.config') -Value $webConfig -Encoding UTF8

    if (-not (Test-Path 'IIS:\AppPools\SIGAO')) { New-WebAppPool -Name 'SIGAO' | Out-Null }
    Set-ItemProperty 'IIS:\AppPools\SIGAO' -Name managedRuntimeVersion -Value ''
    if (-not (Get-Website -Name 'SIGAO')) {
        New-Website -Name 'SIGAO' -PhysicalPath (Join-Path $InstallRoot 'iis') -ApplicationPool 'SIGAO' `
            -HostHeader $PublicHostName -Port 80 | Out-Null
    } else {
        # New public host name: the bindings of the old one go (with the certificate registered for it), so the site
        # answers to the new name only. Bindings added by hand for other names (the server's Windows name) stay.
        if ($previousHost -and $previousHost -ne $PublicHostName) {
            foreach ($binding in @(Get-WebBinding -Name 'SIGAO' -HostHeader $previousHost)) {
                Write-Host "    removing binding $($binding.protocol) $($binding.bindingInformation)"
                if ($binding.protocol -eq 'https' -and $binding.certificateHash) { $binding.RemoveSslCertificate() }
                Remove-WebBinding -Name 'SIGAO' -Protocol $binding.protocol -BindingInformation $binding.bindingInformation
            }
        }
        if (-not (Get-WebBinding -Name 'SIGAO' -Protocol http -Port 80 -HostHeader $PublicHostName)) {
            New-WebBinding -Name 'SIGAO' -Protocol http -Port 80 -HostHeader $PublicHostName
            Write-Host "    binding http *:80:$PublicHostName added"
        }
    }
    if ($Cert) {
        if (-not (Get-WebBinding -Name 'SIGAO' -Protocol https -Port 443 -HostHeader $PublicHostName)) {
            New-WebBinding -Name 'SIGAO' -Protocol https -Port 443 -HostHeader $PublicHostName -SslFlags 1
            Write-Host "    binding https *:443:$PublicHostName added"
        }
        # A renewed certificate (new thumbprint) replaces the old one; the same one is left alone
        $https = Get-WebBinding -Name 'SIGAO' -Protocol https -Port 443 -HostHeader $PublicHostName
        if ($https.certificateHash -ne $CertificateThumbprint) {
            if ($https.certificateHash) { $https.RemoveSslCertificate() }
            $https.AddSslCertificate($CertificateThumbprint, 'My')
            Write-Host "    certificate $CertificateThumbprint ($($Cert.Subject), expires $($Cert.NotAfter.ToString('yyyy-MM-dd'))) on https *:443:$PublicHostName"
        }
    } elseif (Get-WebBinding -Name 'SIGAO' -Protocol https) {
        Write-Host '    the site still has an HTTPS binding, but no -CertificateThumbprint was given: the rules now send no' -ForegroundColor Yellow
        Write-Host '    HTTP->HTTPS redirect. Pass the thumbprint again to keep HTTPS as the only way in.' -ForegroundColor Yellow
    }
    foreach ($rule in 'IIS-WebServerRole-HTTP-In-TCP', 'IIS-WebServerRole-HTTPS-In-TCP') {
        Get-NetFirewallRule -Name $rule -ErrorAction SilentlyContinue | Enable-NetFirewallRule
    }
    Start-Website -Name 'SIGAO' -ErrorAction SilentlyContinue
}

# ---- Running release -----------------------------------------------------------------------------------------------
# The API reads its settings at start only: a release already running is restarted to take the new address.
if ($settingsChanged -and (Get-CurrentRelease $InstallRoot) -and
    (Get-Service -Name $ApiService -ErrorAction SilentlyContinue).Status -eq 'Running') {
    Write-Step 'Restarting the services for the new settings'
    Stop-SigaoServices
    if (Start-SigaoServices $config) { Write-Host "    running, now at $publicUrl" -ForegroundColor Green }
    else { Write-Host "    the services did not pass their health checks: see $InstallRoot\logs" -ForegroundColor Red }
}

Write-Host ''
Write-Host 'Server prepared. Next:' -ForegroundColor Green
Write-Host "  1. Review $settingsFile (Smtp section, EnableVirusScan)."
Write-Host "  2. .\Deploy-SigaoRelease.ps1 -Package <sigao-<version>.zip> -InstallRoot $InstallRoot"
Write-Host "  3. New database only: .\New-SigaoAdmin.ps1 -Email <address> -InstallRoot $InstallRoot"
