# Deploying SIGAO on Windows Server

Step-by-step guide to install SIGAO on one Windows Server (2019 or 2022) and to ship new releases to it.
`DEPLOYMENT.md` stays the reference for configuration variables, health checks, backup, restore and rollback; this
guide is the practical procedure, and the scripts in `scripts/deploy/` automate it.

## Architecture on the server

```
 Users ──HTTPS 443──► IIS (site "SIGAO", URL Rewrite + ARR)
                         │  sets X-Forwarded-For / X-Forwarded-Proto
                         ▼
              SigaoWeb service  (Next.js, node server.js)   127.0.0.1:3000
                         │  /api/* rewrite + server calls
                         ▼
              SigaoApi service  (ASP.NET Core, sigao.api.exe) 127.0.0.1:5010
                         │
                         ▼
              SQL Server (Express or Standard)   +   D:\sigao\documents
```

- Only IIS is reachable from the network. Both services listen on `127.0.0.1` only.
- Each service runs under its own virtual account (`NT SERVICE\SigaoApi`, `NT SERVICE\SigaoWeb`): no password to
  manage, no administrator rights.
- Secrets (connection string, JWT key, SMTP password) are in `D:\sigao\config\api.settings.json`, readable by
  administrators and the API service only.

Folder layout created on the server (`D:\sigao` by default, `C:\sigao` if there is no D: drive):

| Folder | Content |
|---|---|
| `releases\<version>\` | one folder per release: `api\`, `web\`, `scripts\`, `VERSION` |
| `current` | junction to the running release; the services start from it |
| `config\` | `api.settings.json` (secrets), `deploy.json` (server layout), `previous-release.txt` |
| `documents\` | uploaded documents (back up with the database) |
| `logs\api\`, `logs\web\` | API logs (JSON lines, `security\` sub-folder) and web server logs |
| `backups\` | database backups and the documents copy |
| `services\` | `SigaoWeb.exe` (WinSW) and its `SigaoWeb.xml` |
| `iis\` | `web.config` of the IIS site (reverse proxy rules) |

## 1. Prepare the server (once)

Install, as an administrator:

| Component | Where | Notes |
|---|---|---|
| IIS | Server Manager > Add Roles > Web Server (IIS) | include *Management Tools > IIS Management Scripts and Tools* |
| URL Rewrite 2.1 | https://www.iis.net/downloads/microsoft/url-rewrite | |
| Application Request Routing 3.0 | https://www.iis.net/downloads/microsoft/application-request-routing | |
| .NET 10 **Hosting Bundle** | https://dotnet.microsoft.com/download/dotnet/10.0 | the ASP.NET Core runtime; install *after* IIS |
| Node.js 22 LTS (x64 `.msi`) | https://nodejs.org | installs to `C:\Program Files\nodejs` for all users |
| SQL Server 2022 Express (or the edition ONSSA licenses) | https://www.microsoft.com/sql-server | with the command line tools (`sqlcmd`) |
| WinSW **v2.12.0**, file `WinSW-x64.exe` | https://github.com/winsw/winsw/releases/tag/v2.12.0 | runs Node.js as a Windows service; just download it |

Then:

- **Certificate**: import the site's certificate (with its private key) into *Local Computer > Personal* and note its
  thumbprint: `Get-ChildItem Cert:\LocalMachine\My | Format-List Subject, Thumbprint, NotAfter`.
- **DNS**: the public host name (for example `sigao.example.org`) must point at the server.
- **Time**: the server must be time-synchronised (history dates use the server clock).
- **SQL rights**: the administrator who runs the deployment scripts must be `sysadmin` on the SQL instance (the
  scripts create the database and apply migrations under that account; the API service itself only gets read/write).
- After installing the Hosting Bundle, open a **new** PowerShell window so `dotnet` is on the PATH.

## 2. Build a release package (build or development machine)

Needs the .NET 10 SDK, Node.js 22 and both repositories side by side (`SIGAO-API` and `SIGAO-3`).

```powershell
cd SIGAO-API\scripts\deploy
.\Build-SigaoRelease.ps1
```

It publishes the API, builds the web app as a Next.js *standalone* server for `http://127.0.0.1:5010/api`, copies
the deployment and backup scripts, and writes `..\..\..\release\sigao-<version>.zip` (the version is the date plus
the git commits of both repositories; `-Version 1.4.0` to choose one). Add `-CleanInstall` to run `npm ci` first.

The web build goes to `SIGAO-3\.next-release`, so a dev server running on `.next` is not disturbed.

Copy the zip to the server (for example `C:\deploy\`) and unzip it there **once** to get the scripts for step 3:
right-click > Properties > *Unblock* first, or `Unblock-File` it, or Windows refuses to run the scripts.

## 3. Install the server (once)

In an elevated PowerShell, from the unzipped package's `scripts` folder:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Install-SigaoServer.ps1 -PublicHostName sigao.example.org `
    -CertificateThumbprint <thumbprint> `
    -WinSWPath C:\deploy\WinSW-x64.exe `
    -SqlServer '.\SQLEXPRESS' -Database SIGAO_DB
```

Options: `-InstallRoot E:\sigao`, `-ApiPort`, `-WebPort`, `-SkipIis` (another proxy in front),
`-SkipDatabase` (database prepared by a DBA). Without `-CertificateThumbprint` the site is HTTP only: acceptable on a
test server, never in production.

What it does: checks the prerequisites, creates the folders, writes `config\api.settings.json` with a new random
JWT key, creates the empty database, registers the two Windows services (automatic start, restart on failure, web
after API, API after SQL Server), grants each service account only the folders it needs, creates the SQL login
`NT SERVICE\SigaoApi` (`db_datareader` + `db_datawriter`), and creates the IIS site with HTTPS, an HTTP→HTTPS
redirect, a 100 MB upload limit and the reverse-proxy rules. Running it again is safe: the settings file is never
overwritten.

Then **edit `D:\sigao\config\api.settings.json`** (Notepad as administrator):

- `Smtp`: the mail relay (`Host`, `Port`, `Username`, `Password`, `FromEmail`, `EnableSsl`); password-reset e-mails
  depend on it.
- `DocumentManagement.EnableVirusScan`: `true` to scan uploads with the server antivirus.
- Any other setting of `appsettings.json` can be overridden here with the same structure.

Settings take effect when the API service restarts (`Restart-Service SigaoApi`).

## 4. Deploy a release (first time and every release)

```powershell
cd C:\deploy\sigao-<version>\scripts
.\Deploy-SigaoRelease.ps1 -Package C:\deploy\sigao-<version>.zip
```

It unpacks the release into `releases\<version>`, backs up the database and documents, lists then applies the
pending migrations, stops the web server and the API, points `current` at the new release, starts the API then the
web server, and checks `http://127.0.0.1:5010/health/ready` and `http://127.0.0.1:3000/api/health?deep=1`.
It keeps the last 5 releases. `-SkipBackup` skips the backup (first deployment on an empty database only).

On the first deployment the database is empty; then create the first administrator:

```powershell
.\New-SigaoAdmin.ps1 -Email admin@example.org -FullName 'Administrateur SIGAO'
```

It prints a temporary password once; the account must change it at the first sign-in. To fill the reference
tables (directions, divisions), run `dotnet run -- --generate-seed-sql` on the development machine and execute the
produced `Data/SeedData/seed_data.sql` on the server with `sqlcmd -S .\SQLEXPRESS -E -d SIGAO_DB -i seed_data.sql`.

**Moving an existing database instead**: back it up on the source machine with `Backup-SigaoDatabase.ps1`, copy the
`.bak` and the documents folder, restore with `Restore-SigaoDatabase.ps1 -TargetDatabase SIGAO_DB -ReplaceExisting`
(see `DEPLOYMENT.md` section 5), copy the documents into `D:\sigao\documents`, run `Install-SigaoServer.ps1` again so
the SQL login is mapped into the restored database, then deploy.

Check from a user workstation: `https://<site>/api/health?deep=1` answers 200, sign in, open a dossier, preview a
document, and send a password-reset e-mail to yourself.

## 5. Rollback

```powershell
.\Deploy-SigaoRelease.ps1 -Rollback
```

Points `current` back at the previous release and restarts both services. The database is not changed: this is
enough when the new release's migrations only added columns or tables (the case so far). Otherwise restore the
backup taken by the deployment, as described in `DEPLOYMENT.md` section 6.

## 6. Daily backup

Schedule the backup with Task Scheduler (SQL Server Express has no SQL Agent):

```powershell
$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument ('-NoProfile -ExecutionPolicy Bypass -File ' +
    '"D:\sigao\current\scripts\Backup-SigaoDatabase.ps1" -SqlServer ".\SQLEXPRESS" -Database SIGAO_DB ' +
    '-BackupDir D:\sigao\backups -DocumentsPath D:\sigao\documents -RetentionDays 30')
$trigger = New-ScheduledTaskTrigger -Daily -At 2am
Register-ScheduledTask -TaskName 'SIGAO backup' -Action $action -Trigger $trigger -User 'SYSTEM' -RunLevel Highest
```

`SYSTEM` is `sysadmin` on a default SQL Server Express installation; otherwise use an account that is. Copy
`D:\sigao\backups` off the server (network share, ONSSA's backup system).

## 7. Operating the services

```powershell
Get-Service SigaoApi, SigaoWeb
Restart-Service SigaoApi -Force; Start-Service SigaoWeb   # SigaoWeb depends on the API and stops with it
Stop-Service SigaoWeb, SigaoApi
Start-Service SigaoApi, SigaoWeb
Invoke-WebRequest http://127.0.0.1:5010/health/ready -UseBasicParsing
Invoke-WebRequest 'http://127.0.0.1:3000/api/health?deep=1' -UseBasicParsing
```

Logs: `D:\sigao\logs\api\sigao-api-<date>.json` (one JSON event per line; search on the `X-Correlation-ID` shown
with an error), `D:\sigao\logs\api\security\`, `D:\sigao\logs\web\SigaoWeb.out.log` / `.err.log` and
`SigaoWeb.wrapper.log`. A service that does not start at all: *Event Viewer > Windows Logs > Application*.

## 8. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `Deploy` stops at the dry run with "database unreachable" | SQL Server stopped, wrong `-SqlServer`, or the administrator running the script has no SQL login |
| `/health/ready` 503 `database: unreachable` while the dry run worked | the API service account has no access: run `Install-SigaoServer.ps1` again (it creates the login and the database user); after a restore it must be run again |
| `/health/ready` 503 `document-storage: not writable` | `D:\sigao\documents` missing or its rights changed: run `Install-SigaoServer.ps1` again |
| SigaoApi stops at start, log says "configuration is incomplete" | a mandatory setting is missing from `api.settings.json` (the message names it) |
| SigaoWeb stops at start, `.err.log` says "build was made for another API" | the package was built with another `-ApiUrl` than the server's API address; rebuild with the default or matching value |
| Browser: 502.3 from IIS | SigaoWeb is not running or not on the port of the IIS rule (`D:\sigao\iis\web.config`) |
| Browser: 404 on every page from IIS | URL Rewrite or ARR missing, or ARR proxy disabled (*IIS Manager > server > Application Request Routing Cache > Server Proxy Settings > Enable proxy*) |
| Upload of a large file fails with 413/404.13 | the limit in `D:\sigao\iis\web.config` (`maxAllowedContentLength`) and `Server:MaxRequestBodyBytes` of the API must allow it |
| Users are signed out after a deployment | expected only if `Jwt.SecretKey` changed; it is kept across releases |
| Password-reset link opens `localhost` | `Frontend.BaseUrl` in `api.settings.json` must be the public HTTPS address |
| SQL Server on another machine | virtual accounts cannot sign in there: use SQL authentication in the connection string, or run SigaoApi under a gMSA (`sc.exe config SigaoApi obj= DOMAIN\gmsa$`) |

## Notes

- The ARR change made by the install script is server-wide: proxy enabled, 5-minute timeout, response buffering
  off, and ARR's own client-IP header renamed to `X-ARR-Client-IP` (the site rule sets `X-Forwarded-For` to the real
  client address itself, so a client cannot forge it; the API's sign-in rate limit relies on it).
- The web server's `API_URL` is written into the build and checked at start; the package is built for
  `http://127.0.0.1:5010/api`. A different API port means building with `-ApiUrl` and installing with `-ApiPort`.
- The API can also run outside a service for diagnosis, in the release folder:
  `$env:ASPNETCORE_ENVIRONMENT='Production'; $env:SIGAO_SETTINGS_FILE='D:\sigao\config\api.settings.json'; .\sigao.api.exe`
