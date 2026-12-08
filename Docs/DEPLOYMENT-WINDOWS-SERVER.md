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

`Install-SigaoPrerequisites.ps1` (in the package's `scripts` folder, see step 2) installs all of the components below
in the right order, skips what is already there, and checks the published checksums of the .NET and Node.js
installers. In an elevated PowerShell:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Install-SigaoPrerequisites.ps1                    # IIS, URL Rewrite, ARR, Hosting Bundle, Node.js 22, sqlcmd, WinSW, SQL Server Express
.\Install-SigaoPrerequisites.ps1 -SkipSqlServer     # SQL Server already installed, or on another machine
```

Server without internet access: run `.\Install-SigaoPrerequisites.ps1 -DownloadOnly -DownloadDir E:\prereqs` on a
machine that has it, copy the folder over, then `.\Install-SigaoPrerequisites.ps1 -Offline -DownloadDir E:\prereqs`.
Files land in `C:\deploy\prereqs` by default; WinSW is `C:\deploy\prereqs\WinSW-x64.exe` for step 3. SQL Server
Express is installed as instance `SQLEXPRESS` (`-SqlInstanceName` to change), shared memory only (no network
protocol), with the local Administrators group as `sysadmin`. Restart the server if the script asks for it, then open
a new elevated PowerShell.

The same components, to install by hand instead:

| Component | Where | Notes |
|---|---|---|
| IIS | Server Manager > Add Roles > Web Server (IIS) | include *Management Tools > IIS Management Scripts and Tools* |
| URL Rewrite 2.1 | https://www.iis.net/downloads/microsoft/url-rewrite | |
| Application Request Routing 3.0 | https://www.iis.net/downloads/microsoft/application-request-routing | |
| .NET 10 **Hosting Bundle** | https://dotnet.microsoft.com/download/dotnet/10.0 | the ASP.NET Core runtime; install *after* IIS |
| Node.js 22 LTS (x64 `.msi`) | https://nodejs.org | installs to `C:\Program Files\nodejs` for all users |
| SQL Server Express 2022 or 2025 (or the edition ONSSA licenses) | https://www.microsoft.com/sql-server | |
| sqlcmd | https://github.com/microsoft/go-sqlcmd/releases | SQL Server 2022 and later no longer install it |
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
It also generates `scripts
eference-data.sql` from `Data/SeedData/*.csv` for the first deployment.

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

**No domain name or certificate yet**: give the server's IP address as the host name and leave out the certificate.
The address must be static (or a DHCP reservation), and users must type exactly it: the site answers to that host
name only (`New-WebBinding -Name SIGAO -Protocol http -Port 80 -HostHeader <SERVERNAME>` adds the Windows name).

```powershell
.\Install-SigaoServer.ps1 -PublicHostName 10.0.0.25 -WinSWPath C:\deploy\prereqs\WinSW-x64.exe -SqlServer '.\SQLEXPRESS' -Database SIGAO_DB
```

Passwords and documents then cross the network in clear text: a test or pilot on the internal network only. Moving to
the domain name and HTTPS later is one command, see [Changing the public address](#changing-the-public-address-domain-name-https-certificate-renewal).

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

It prints a temporary password once; the account must change it at the first sign-in. Then load the reference
tables (directions, divisions from `Data/SeedData/*.csv`, packaged as `scripts
eference-data.sql`):

```powershell
.\Import-SigaoReferenceData.ps1
```

It is refused on a database that already has directions (it would overwrite the names edited in *Administration >
Organisation*); `-Force` re-applies the package's values anyway.

### Existing database (already on the server, or moved there)

When the server's SQL Server already holds a SIGAO database (a copy of an earlier one, at an older migration level),
keep it: no `New-SigaoAdmin.ps1`, no `Import-SigaoReferenceData.ps1`, the users and their passwords stay.

1. **Prerequisites** without SQL Server: `.\Install-SigaoPrerequisites.ps1 -SkipSqlServer` (sqlcmd is still installed).
2. **Documents first.** Copy the *contents* of the old `uploads\documents` folder (the GUID sub-folders) into
   `D:\sigao\documents`, before any deployment. The database stores `/uploads/documents/<folder>/<file>`, which the API
   reads as `D:\sigao\documents\<folder>\<file>`. The first migration gives every older document a version with the
   SHA-256 of its file, once and for all: a file not in place then keeps a version without a hash.
3. **Install** with that database's name: `.\Install-SigaoServer.ps1 ... -SqlServer '<instance>' -Database <name>`. An
   existing database is kept; the script only adds the `NT SERVICE\SigaoApi` login as reader/writer. Run it again after
   any restore of the database.
4. **Deploy** as in step 4, **without** `-SkipBackup`: it backs up the database and the documents, lists the pending
   migrations, and **stops before changing anything** if document files of the database are missing from
   `D:\sigao\documents` (the dry run names the first one). Copy them and deploy again, or add `-AllowMissingDocuments`
   to go on without them. Then it applies the migrations and rebuilds what the newer schema adds from the history
   (stage transitions marked « reconstitué », document versions, archives of dossiers past contractualisation).
5. Users sign in again (new JWT key on this server); their accounts and passwords are unchanged.

What to check in the dry-run output of step 4: `Database has N migration(s) applied, M pending`. N must not be 0 on an
existing database: 0 means the copy has no `__EFMigrationsHistory` table (database created without EF migrations),
and the migration would fail on the first table that already exists (rolled back, nothing changed); ask for help
before going on. "migrations this build does not know" means the database was migrated by a newer release.

Rehearsed on a copy of a database at 18 of 26 migrations: 8 applied in under a second, 31 stage moves rebuilt, a
second run changed nothing.

To move a database from another machine first: back it up there with `Backup-SigaoDatabase.ps1`, restore it on the
server with `Restore-SigaoDatabase.ps1 -TargetDatabase SIGAO_DB -ReplaceExisting` (see `DEPLOYMENT.md` section 5),
then follow the steps above.

Check from a user workstation: `https://<site>/api/health?deep=1` answers 200, sign in, open a dossier, preview a
document, and send a password-reset e-mail to yourself.

### Changing the public address (domain name, HTTPS, certificate renewal)

From an IP address to a domain name, from HTTP to HTTPS, or to a renewed certificate: point the DNS name at the
server, import the certificate (step 1), then run the install script again with the new values, from the `scripts`
folder of the running release (`D:\sigao\current\scripts`):

```powershell
.\Install-SigaoServer.ps1 -PublicHostName sigao.example.org -CertificateThumbprint <thumbprint> -SqlServer '.\SQLEXPRESS' -Database SIGAO_DB
```

It compares with the address of its previous run (`config\deploy.json`) and:

- updates in `config\api.settings.json` `AllowedHosts` (old host name out, new one in), `Frontend.BaseUrl` (the
  address in password-reset e-mails) and an `Smtp.FromEmail` still at `noreply@<old host>`. The file is copied to
  `api.settings.json.<date>.bak` first; the JWT key, the SMTP password and every other setting are kept. A
  `Frontend.BaseUrl` edited by hand to another address is kept, with a warning;
- replaces the IIS bindings of the old host name by HTTP and HTTPS bindings for the new one, with the certificate,
  and adds the HTTP→HTTPS redirect. Bindings added by hand for other names stay;
- restarts the services when a release is running, and checks their health.

No new package is needed. Users then open `https://sigao.example.org`; the old address no longer answers. For a
renewed certificate, the same command with the new thumbprint swaps it on the binding.

### Server without IIS, database on another server

When the server's IIS already serves something else (port 80 taken), skip IIS: users reach the web server directly on
its port, over HTTP. The API stays on `127.0.0.1`.

```powershell
.\Install-SigaoServer.ps1 -PublicHostName 192.168.4.141 -SkipIis -WebListenAddress 0.0.0.0 -WebPort 3001 `
    -InstallRoot C:\sigao-v2 -WinSWPath C:\deploy\WinSW-x64.exe -SqlServer DBSERVER -Database SIGAO_V2 -SkipDatabase
.\Deploy-SigaoRelease.ps1 -Package C:\deploy\sigao-<version>.zip -InstallRoot C:\sigao-v2
```

- The site is `http://192.168.4.141:3001`; the script opens the firewall for that port (`-WebAllowedFrom LocalSubnet`
  or addresses to narrow it) and writes that address into `Frontend.BaseUrl`.
- `-InstallRoot` is required on every command when it is not `D:\sigao`/`C:\sigao`. The install refuses a folder that
  holds something else than a SIGAO installation.
- No Install-SigaoPrerequisites.ps1 (it installs IIS, URL Rewrite and ARR): install Node.js 22, sqlcmd and WinSW by hand.
- With SQL Server on another machine (`-SkipDatabase`, the database prepared by its DBA), the API service signs in as
  the computer account: the install prints the login and user to create. The deployment's database backup goes to
  that server's default backup folder; the documents are copied to `<InstallRoot>\backups\documents`.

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
| Password-reset link opens `localhost` or an old address | `Frontend.BaseUrl` in `api.settings.json` must be the public address; running `Install-SigaoServer.ps1` again with `-PublicHostName` sets it, unless it was edited by hand (the script then warns) |
| Site unreachable after a change of address | the old host name no longer has a binding: use the new address; check DNS with `Resolve-DnsName <name>` from a workstation |
| SQL Server on another machine: `/health/ready` 503 `database: unreachable` | the service signs in there as the computer account (`DOMAIN\SERVER$`), which needs a login and a database user: `Install-SigaoServer.ps1` prints the SQL for the DBA. Outside a domain, SQL authentication in the connection string |
| SQL Server on another machine: the deployment's backup fails | the account running `Deploy-SigaoRelease.ps1` needs `db_owner` on the database (BACKUP) and `CREATE ANY DATABASE` on the server (RESTORE VERIFYONLY) |

## Notes

- The ARR change made by the install script is server-wide: proxy enabled, 5-minute timeout, response buffering
  off, and ARR's own client-IP header renamed to `X-ARR-Client-IP` (the site rule sets `X-Forwarded-For` to the real
  client address itself, so a client cannot forge it; the API's sign-in rate limit relies on it).
- The web server's `API_URL` is written into the build and checked at start; the package is built for
  `http://127.0.0.1:5010/api`. A different API port means building with `-ApiUrl` and installing with `-ApiPort`.
- The API can also run outside a service for diagnosis, in the release folder:
  `$env:ASPNETCORE_ENVIRONMENT='Production'; $env:SIGAO_SETTINGS_FILE='D:\sigao\config\api.settings.json'; .\sigao.api.exe`
