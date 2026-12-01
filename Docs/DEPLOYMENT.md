# SIGAO: deployment, backup, recovery and rollback

Scope: the whole application, which is three parts that are released together.

| Part | Repository | Runs as | Listens on |
|---|---|---|---|
| API | `SIGAO-API` (ASP.NET Core 10) | `sigao.api.dll` | `http://localhost:5010` |
| Web | `SIGAO-3` (Next.js 16) | `next start` | `http://localhost:3000` |
| Data | SQL Server database + the documents folder | SQL Server service | instance of the server |

Hosting assumed here is the one recorded in `perf/PHASE0.md`: **one Windows server** running the API, the web server
and SQL Server Express together. Users reach the web server only; the API is called by the web server on loopback.

`DEPLOYMENT-WINDOWS-SERVER.md` is the step-by-step installation on that server: IIS as HTTPS reverse proxy, both
processes as Windows services, and the scripts in `scripts/deploy/` that build a release package, prepare the server,
deploy, roll back and create the first administrator. Section 8 lists what must still be checked on ONSSA's
infrastructure before the first release.

## 1. Configuration

Configuration comes from environment variables of the account that runs each process. Nothing secret is in
`appsettings.json`, and `appsettings.*.json` files are ignored by git.

### API (required: the API refuses to start without them)

| Variable | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_URLS` | `http://localhost:5010` (loopback only: the API is not exposed to the network) |
| `ConnectionStrings__DefaultConnection` | the production database. There is no default: a missing value stops the start |
| `Jwt__SecretKey` | at least 32 random characters, different per environment. Example: `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))` |
| `DocumentManagement__StoragePath` and `FileStorage__StoragePath` | the same **absolute** folder, outside the release folder (for example `D:\sigao\documents`) |

### API (expected: a warning is logged at start while they keep their development value)

| Variable | Value |
|---|---|
| `Frontend__BaseUrl` | the public HTTPS address of the site; used for CORS and in password-reset e-mails |
| `Smtp__Host`, `Smtp__Port`, `Smtp__Username`, `Smtp__Password`, `Smtp__FromEmail`, `Smtp__EnableSsl` | ONSSA's mail relay (the committed value is a Mailtrap sandbox) |
| `AllowedHosts` | the host name(s) of the site |
| `DocumentManagement__EnableVirusScan` | `true` to scan uploads with the server's antivirus (AMSI) |
| `Security__KnownProxies__0`, `__1`… | IP of a reverse proxy that is not on this machine (loopback is trusted already) |
| `SIGAO_VERSION` | release identifier, shown by `/health/*` and stamped on every log line |

### API (optional: the user consultation, « Consultation SIGAO »)

| Variable | Value |
|---|---|
| `Consultation__ClosesAt` | last day contributions are accepted, e.g. `2026-12-31` (a date alone closes at the end of that day, UTC). Unset: open |
| `Consultation__SubmissionsPerHour` | contributions one person may send in an hour (default `5`) |

The questionnaire is at `https://<site>/consultation` (any signed-in user; a signed-out visitor signs in and comes back to it). Contributions are reviewed at `https://<site>/admin/consultation` by Admin and by users holding the `ReviewFeedback` permission (FunctionalAdmin by default, grantable in Utilisateurs). Its tables (`FeedbackSubmissions`, `FeedbackAnswers`, `FeedbackItems`, `FeedbackAttachments`) come with migration `20261115202924_ConsultationFeedback`: run `--migrate` as for any release. Attachments are stored under `FileStorage__StoragePath\consultation` and are included in the documents folder backup.

### Web

| Variable | Value |
|---|---|
| `NODE_ENV` | `production` |
| `API_URL` | `http://localhost:5010/api`, **at build time and at start, the same value**. The server refuses to start when it is missing or differs from the build |
| `SIGAO_VERSION` | same release identifier as the API |
| `PORT` | `3000` unless the proxy expects another |

## 2. Release procedure

Run every step; stop at the first one that fails.

1. **Build** (build machine or the server):
   - API: `dotnet publish sigao.api.csproj -c Release -o <release>\api`
   - Web: `npm ci`, then `npm run build` with `API_URL` set. Ship `.next`, `public`, `package.json`,
     `package-lock.json`, then `npm ci --omit=dev --ignore-scripts` in the release folder.
2. **Back up** the database and the documents (section 4). Keep the name of the `.bak` file: it is the rollback point.
3. **Look at the schema changes** this release brings:
   `dotnet <release>\api\sigao.api.dll --migrate --dry-run` lists the pending migrations and changes nothing.
4. **Stop** the web server, then the API.
5. **Migrate**: `dotnet <release>\api\sigao.api.dll --migrate`. Exit code 0 means the schema is up to date. It refuses
   to run against a database that does not exist or that a newer release has already migrated. Each migration runs in
   its own transaction.
6. **Start** the API, then the web server.
7. **Check** (section 3) before telling users the site is back.

The API never changes the schema on an ordinary start. A release started on a database that was not migrated answers
`503` on `/health/ready` with `migrations pending` and the names of the missing migrations.

## 3. Health checks and what a failure means

| URL | 200 means | Failure means |
|---|---|---|
| `http://localhost:3000/api/health` | the web server answers | web process down or not started (see its log: a configuration error is the first line) |
| `http://localhost:5010/health/live` | the API process answers | API process down or not started (configuration errors are logged as `FTL` at start) |
| `http://localhost:5010/health/ready` | database reachable, schema current, documents folder writable | `database: unreachable` = SQL Server stopped, wrong connection string or no permission; `database: migrations pending` = step 5 was skipped; `document-storage: not writable` = folder missing or the service account lost its rights |
| `http://localhost:3000/api/health?deep=1` | all of the above, through the web server | `api: Unreachable` = the web server cannot reach the API (wrong `API_URL`, API down) |

Point the monitoring at `/api/health?deep=1` through the public address (it also proves the proxy and the certificate),
and at `/health/ready` locally. The probes are anonymous and return statuses only.

After a release, also: sign in, open a dossier, open a document preview, and check that the log files of the day
contain no `Error` or `Fatal` line.

## 4. Backup

`scripts\ops\Backup-SigaoDatabase.ps1` writes a full, checksummed backup, verifies it can be read back, copies the
documents folder next to it and prunes old backups:

```powershell
.\scripts\ops\Backup-SigaoDatabase.ps1 -SqlServer '.\SQLEXPRESS01' -Database SIGAO_DB `
    -BackupDir D:\sigao\backups -DocumentsPath D:\sigao\documents -RetentionDays 30
```

- Schedule it daily (Task Scheduler) under an account allowed to back up the database, and before every release.
- The database and the documents folder are one unit: a `Documents` row points at a file. Always back up both in the
  same run.
- Copy `D:\sigao\backups` to another machine or to ONSSA's backup system. A backup on the server's own disk does not
  survive the loss of that disk.
- SQL Server Express has no SQL Agent: the schedule must be a Windows scheduled task.

## 5. Restore

Test the restore regularly; an untested backup is an assumption.

```powershell
# Restore test: restores under another name, runs DBCC CHECKDB, prints row counts and the schema version, drops the copy
.\scripts\ops\Restore-SigaoDatabase.ps1 -SqlServer '.\SQLEXPRESS01' -BackupFile D:\sigao\backups\SIGAO_DB-<date>.bak `
    -TargetDatabase SIGAO_DB_RESTORE_TEST -DropAfterCheck
```

Recovery after an incident:

1. Stop the web server and the API.
2. `.\scripts\ops\Restore-SigaoDatabase.ps1 ... -TargetDatabase SIGAO_DB -ReplaceExisting` (asks for the database
   name to be typed).
3. Restore the documents folder from the same backup run (`D:\sigao\backups\documents`).
4. Start the release that matches the backup's schema version (printed by the script as `LastMigration`), then run
   the checks of section 3.

Everything recorded after the backup is lost by a restore. Tell users which period must be entered again.

## 6. Rollback of a release

| Situation | Action |
|---|---|
| The new release fails its checks and its migrations only **added** columns or indexes | Stop both servers, start the previous release folder. The previous code ignores the added columns. No restore, no data loss |
| The new release changed or removed existing columns or data | Stop both servers, restore the pre-release backup (section 5), start the previous release. Data entered since the backup is lost |
| Only the web server is at fault | Start the previous web release with the same `API_URL`; the API stays |

Keep the previous release folder until the new one has run for a few days. Every migration so far is additive; the
description at the top of each file in `Migrations/` says what it does.

## 7. Logs and audit trail

- API: `logs\sigao-api-<date>.json` (one JSON event per line, 90 files kept, 100 MB per file) and
  `logs\security\sigao-security-<date>.json` (sign-ins, refusals, account changes; 365 files kept). Paths are relative
  to the folder the API starts in: start it from a fixed working folder, or set `Serilog__WriteTo__1__Args__path` and
  `Logging__Security__Path` to absolute paths outside the release folder.
- Web: JSON lines on standard output. Redirect the service's output to a file and rotate it (the service wrapper's
  job), or collect it with the log agent in use at ONSSA.
- Every request carries an `X-Correlation-ID` from the browser to the API: search both logs on that value. The
  identifier is also the `requestId` of an error answer shown to a user.
- Passwords, tokens and reset links are never logged; e-mail addresses are masked.
- The business audit trail is in the database, not in the log files: `ProjectHistories` (workflow decisions) and
  `AuditLogs` (document and account operations). They are covered by the database backup.

## 8. To set up and verify on ONSSA infrastructure (not verifiable from the repositories)

1. **HTTPS and reverse proxy.** A proxy (IIS with ARR, or another) must terminate TLS and forward to
   `http://localhost:3000`. It must overwrite `X-Forwarded-For` with the real client address (the sign-in rate limit
   uses it) and send `X-Forwarded-Proto: https` (the session cookie is marked `Secure` from it). Ports 3000 and 5010
   must not be reachable from the network.
2. **Services.** Both processes must run as Windows services (or scheduled at start-up) under a dedicated,
   non-administrator account, restart on failure, and start after SQL Server. `scripts/deploy/Install-SigaoServer.ps1`
   sets this up (virtual accounts `NT SERVICE\SigaoApi` and `NT SERVICE\SigaoWeb`): check it on the real server.
3. **Database account.** The connection string should use an account limited to the SIGAO database (`db_datareader`,
   `db_datawriter`); migrations (step 5) need `db_ddladmin` and can run under a separate account.
4. **Secrets.** `Jwt__SecretKey`, the SQL password if SQL authentication is used and the SMTP password are set on
   the server only. Changing `Jwt__SecretKey` signs every user out.
5. **Mail.** Send a real password-reset e-mail through ONSSA's relay and open its link from a user workstation.
6. **Antivirus scan.** With `DocumentManagement__EnableVirusScan=true`, upload the EICAR test file and confirm it is
   refused.
7. **Capacity.** SQL Server Express limits a database to 10 GB and its memory to about 1.4 GB. Documents are stored
   on disk, not in the database; watch the size of both.
8. **Backups off the server**, and one restore test on the production server itself.
9. **Time.** History dates use the server clock: the server must be time-synchronised.
