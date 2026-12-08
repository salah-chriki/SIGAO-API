# Shared functions of the Windows Server deployment scripts (Docs/DEPLOYMENT-WINDOWS-SERVER.md).
# Windows PowerShell 5.1 compatible: no PowerShell 7 syntax.

$ErrorActionPreference = 'Stop'

$script:ApiService = 'SigaoApi'
$script:WebService = 'SigaoWeb'

function Assert-Administrator {
    $principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Run this script from an elevated PowerShell (Run as administrator).'
    }
}

function Write-Step([string]$message) { Write-Host "==> $message" -ForegroundColor Cyan }

function Get-SigaoDeployConfig([string]$InstallRoot) {
    $file = Join-Path $InstallRoot 'config\deploy.json'
    if (-not (Test-Path -LiteralPath $file)) {
        throw "$file not found: run Install-SigaoServer.ps1 first, or pass the right -InstallRoot."
    }
    return Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
}

function Invoke-Sql([string]$SqlServer, [string]$Query, [string]$Database = 'master') {
    if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd was not found on PATH (SQL Server command line tools).' }
    # -E Windows auth, -C trust the server certificate (local instance), -b a SQL error gives a non-zero exit code
    $out = & sqlcmd -S $SqlServer -E -C -b -d $Database -h -1 -W -Q "SET NOCOUNT ON; $Query" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $($out -join ' ')" }
    return $out
}

# '.\SQLEXPRESS' or 'HOST\SQLEXPRESS' -> MSSQL$SQLEXPRESS; '.', '(local)', 'localhost' -> MSSQLSERVER
function Get-SqlServiceName([string]$SqlServer) {
    $parts = $SqlServer.Split('\')
    if ($parts.Count -ge 2 -and $parts[1]) { return 'MSSQL$' + $parts[1] }
    return 'MSSQLSERVER'
}

# True when the SQL Server instance runs on this machine: '.\X', '(local)', 'localhost\X', '127.0.0.1', or this
# computer's name, and its Windows service exists here. A DB server elsewhere writes backups on its own disks and sees
# the services of this machine as its computer account (DOMAIN\COMPUTER$).
function Test-SqlServerLocal([string]$SqlServer) {
    $machine = ($SqlServer.Split('\')[0] -replace '^tcp:', '' -replace ',\d+$', '').Trim()
    $here = @('.', '(local)', 'localhost', '127.0.0.1', '::1', $env:COMPUTERNAME)
    if (-not ($here -contains $machine) -and $machine -notlike "$env:COMPUTERNAME.*") { return $false }
    return [bool](Get-Service -Name (Get-SqlServiceName $SqlServer) -ErrorAction SilentlyContinue)
}

# Address the web server listens on: 127.0.0.1 behind IIS (default), or 0.0.0.0 when users reach it directly on its
# port (Install-SigaoServer.ps1 -WebListenAddress, no IIS). deploy.json files written before the option have none.
function Get-WebListenAddress($Config) {
    $address = [string]$Config.WebListenAddress
    if ($address) { return $address }
    return '127.0.0.1'
}

# Where this machine's own health checks reach the web server
function Get-WebProbeUrl($Config) {
    $address = Get-WebListenAddress $Config
    if (@('0.0.0.0', '::', '*', '+') -contains $address) { $address = '127.0.0.1' }
    return "http://${address}:$($Config.WebPort)"
}

# Environment variables of a service created with New-Service: REG_MULTI_SZ "Environment" under its registry key.
function Set-ServiceEnvironment([string]$Name, [hashtable]$Variables) {
    $key = "HKLM:\SYSTEM\CurrentControlSet\Services\$Name"
    $lines = @($Variables.GetEnumerator() | Sort-Object Name | ForEach-Object { "$($_.Name)=$($_.Value)" })
    New-ItemProperty -Path $key -Name Environment -PropertyType MultiString -Value $lines -Force | Out-Null
}

function Get-ApiEnvironment($Config, [string]$Version) {
    return @{
        ASPNETCORE_ENVIRONMENT = 'Production'
        ASPNETCORE_URLS        = "http://127.0.0.1:$($Config.ApiPort)"
        SIGAO_SETTINGS_FILE    = (Join-Path $Config.InstallRoot 'config\api.settings.json')
        SIGAO_VERSION          = $Version
    }
}

function Write-WebServiceXml($Config, [string]$Version) {
    $root = $Config.InstallRoot
    $node = $Config.NodePath
    $web = Join-Path $root 'current\web'
    $esc = { param($s) [Security.SecurityElement]::Escape([string]$s) }
    $listen = Get-WebListenAddress $Config
    $front = if ($listen -eq '127.0.0.1') { 'IIS forwards the public site to it' } else { 'users reach it directly' }
    $xml = @"
<service>
  <id>$script:WebService</id>
  <name>SIGAO Web</name>
  <description>SIGAO web server (Next.js). Listens on ${listen}:$($Config.WebPort); $front.</description>
  <executable>$(& $esc $node)</executable>
  <arguments>"$(& $esc (Join-Path $web 'server.js'))"</arguments>
  <workingdirectory>$(& $esc $web)</workingdirectory>
  <env name="NODE_ENV" value="production" />
  <env name="NEXT_TELEMETRY_DISABLED" value="1" />
  <env name="HOSTNAME" value="$(& $esc $listen)" />
  <env name="PORT" value="$($Config.WebPort)" />
  <env name="API_URL" value="$(& $esc $Config.ApiUrl)" />
  <env name="NEXT_DIST_DIR" value=".next-release" />
  <env name="SIGAO_VERSION" value="$(& $esc $Version)" />
  <depend>$script:ApiService</depend>
  <startmode>Automatic</startmode>
  <delayedAutoStart>true</delayedAutoStart>
  <stoptimeout>30 sec</stoptimeout>
  <onfailure action="restart" delay="10 sec" />
  <onfailure action="restart" delay="30 sec" />
  <resetfailure>1 hour</resetfailure>
  <logpath>$(& $esc (Join-Path $root 'logs\web'))</logpath>
  <log mode="roll-by-size">
    <sizeThreshold>20480</sizeThreshold>
    <keepFiles>10</keepFiles>
  </log>
</service>
"@
    Set-Content -LiteralPath (Join-Path $root 'services\SigaoWeb.xml') -Value $xml -Encoding UTF8
}

# Runs the API executable of a release for a command (--migrate, --create-admin...) under the current account,
# with the production settings. Returns the exit code; the output lines stay available from Get-SigaoLastApiOutput.
function Invoke-SigaoApiCommand($Config, [string]$ApiDir, [string[]]$Arguments) {
    $exe = Join-Path $ApiDir 'sigao.api.exe'
    if (-not (Test-Path -LiteralPath $exe)) { throw "$exe not found." }
    $saved = @{}
    $vars = Get-ApiEnvironment $Config 'deploy'
    foreach ($k in $vars.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $vars[$k]) }
    Push-Location $ApiDir
    try {
        $lines = @(& $exe @Arguments)
        $code = $LASTEXITCODE
        $script:LastApiOutput = $lines
        $lines | Out-Host
        return $code
    }
    finally {
        Pop-Location
        foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) }
    }
}

function Get-SigaoLastApiOutput { return $script:LastApiOutput }

function Set-JsonMember($Object, [string]$Name, $Value) {
    if ($Object.PSObject.Properties[$Name]) { $Object.$Name = $Value }
    else { $Object | Add-Member -MemberType NoteProperty -Name $Name -Value $Value }
}

# Brings the settings derived from the public address (api.settings.json read with ConvertFrom-Json) in line with a new
# one: AllowedHosts, Frontend:BaseUrl (password-reset links) and an Smtp:FromEmail still at noreply@<old host>.
# A value edited by hand to something else than what the previous address gave is kept, with a warning.
# Changes $Settings in place and returns one line per change (none: nothing to write).
function Update-PublicAddressSettings($Settings, [string]$HostName, [string]$Url, [string]$PreviousHost, [string]$PreviousUrl) {
    $changes = New-Object System.Collections.Generic.List[string]
    $hostChanged = $PreviousHost -and ($PreviousHost -ne $HostName)

    $allowed = [string]$Settings.AllowedHosts
    if ($allowed -ne '*') {
        $hosts = New-Object System.Collections.Generic.List[string]
        foreach ($h in ($allowed -split ';')) {
            $h = $h.Trim()
            if (-not $h -or ($hostChanged -and $h -eq $PreviousHost)) { continue }
            if (-not ($hosts -contains $h)) { $hosts.Add($h) }
        }
        foreach ($h in 'localhost', '127.0.0.1', $HostName) { if (-not ($hosts -contains $h)) { $hosts.Add($h) } }
        $newAllowed = $hosts -join ';'
        if ($newAllowed -ne $allowed) {
            Set-JsonMember $Settings 'AllowedHosts' $newAllowed
            $changes.Add("AllowedHosts: $allowed -> $newAllowed")
        }
    }

    if (-not $Settings.PSObject.Properties['Frontend'] -or -not $Settings.Frontend) { Set-JsonMember $Settings 'Frontend' ([pscustomobject]@{}) }
    $baseUrl = ([string]$Settings.Frontend.BaseUrl).TrimEnd('/')
    if ($baseUrl -ne $Url) {
        if (-not $baseUrl -or ($PreviousUrl -and $baseUrl -eq $PreviousUrl.TrimEnd('/'))) {
            Set-JsonMember $Settings.Frontend 'BaseUrl' $Url
            $changes.Add("Frontend.BaseUrl: $baseUrl -> $Url")
        } else {
            Write-Warning "Frontend.BaseUrl is $baseUrl (set by hand?), kept: password-reset links point there, not at $Url."
        }
    }

    if ($hostChanged -and $Settings.PSObject.Properties['Smtp'] -and $Settings.Smtp -and
        ([string]$Settings.Smtp.FromEmail) -eq "noreply@$PreviousHost") {
        Set-JsonMember $Settings.Smtp 'FromEmail' "noreply@$HostName"
        $changes.Add("Smtp.FromEmail: noreply@$PreviousHost -> noreply@$HostName")
    }

    return $changes.ToArray()
}

function Wait-HttpOk([string]$Url, [int]$TimeoutSec = 90) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $last = ''
    while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        try {
            $r = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 10
            if ($r.StatusCode -eq 200) { return $true }
            $last = "HTTP $($r.StatusCode)"
        } catch {
            $last = $_.Exception.Message
            if ($_.Exception.Response) {
                try { $last += ' ' + (New-Object IO.StreamReader($_.Exception.Response.GetResponseStream())).ReadToEnd() } catch { }
            }
        }
        Start-Sleep -Seconds 3
    }
    Write-Host "    $Url did not answer 200 within $TimeoutSec s: $last" -ForegroundColor Yellow
    return $false
}

function Stop-SigaoServices {
    foreach ($name in @($script:WebService, $script:ApiService)) {
        $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
        if ($svc -and $svc.Status -ne 'Stopped') {
            Write-Host "    stopping $name"
            Stop-Service -Name $name -Force
            $svc.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(60))
        }
    }
}

# Starts the API then the web server, each checked on its health endpoint. Returns $true when both are healthy.
function Start-SigaoServices($Config) {
    Write-Host "    starting $script:ApiService"
    Start-Service -Name $script:ApiService
    $apiOk = Wait-HttpOk "http://127.0.0.1:$($Config.ApiPort)/health/ready" 120
    if (-not $apiOk) { return $false }
    Write-Host "    starting $script:WebService"
    Start-Service -Name $script:WebService
    return (Wait-HttpOk "$(Get-WebProbeUrl $Config)/api/health?deep=1" 120)
}

# Points <root>\current at a release folder (a directory junction, replaced atomically enough for a stopped site).
function Set-CurrentRelease([string]$InstallRoot, [string]$ReleaseDir) {
    $current = Join-Path $InstallRoot 'current'
    if (Test-Path -LiteralPath $current) {
        $item = Get-Item -LiteralPath $current -Force
        if (-not ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "$current exists and is not a junction." }
        cmd /c rmdir "$current" | Out-Null
    }
    New-Item -ItemType Junction -Path $current -Target $ReleaseDir | Out-Null
}

function Get-CurrentRelease([string]$InstallRoot) {
    $current = Get-Item -LiteralPath (Join-Path $InstallRoot 'current') -Force -ErrorAction SilentlyContinue
    if (-not $current) { return $null }
    $target = @($current.Target)[0]
    if (-not $target) { return $null }
    return $target
}

Export-ModuleMember -Function * -Variable ApiService, WebService
