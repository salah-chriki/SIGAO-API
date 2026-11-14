# SIGAO production-readiness audit, 2026-11-14

Scope: `SIGAO-API` (ASP.NET Core 9, EF Core, SQL Server) and `SIGAO-3` (Next.js 15). Nothing is committed.
This round builds on the earlier audits (security `audit/REPORT-2026-11-14.md`, performance `perf/`, code quality,
functional, UX), whose fixes were already in the code and whose test suites were re-run here.

**Verdict: not yet releasable to production.** No known critical defect remains in the code, and the checks that can
run on a development machine pass. What is missing is everything that only exists on ONSSA's infrastructure
(section 6): HTTPS and the reverse proxy, the services, production secrets, mail, and one restore test on the real
server.

## 1. Defects found and fixed

| # | Severity | Defect | Fix | Evidence |
|---|---|---|---|---|
| 1 | Critical | Two saves of the same dossier: the second silently overwrote the first (no concurrency control on `PATCH /api/projects/{id}`) | `Projects.RowVersion` (SQL Server rowversion, additive migration), sent back by the client; a save from an older copy is answered `409 STALE_DOSSIER`, the page says so in French and re-reads the dossier | 5 API tests (stale copy, double submit, 6 concurrent writes → exactly 1 saved); e2e `stale-dossier.spec.ts` |
| 2 | Critical | A failure while writing a history entry was logged and swallowed: a stage could change with no trace in the history | The dossier, lots, bids, markets, remarks and history are written in one transaction; nothing is swallowed | API test `A_write_whose_history_entry_cannot_be_stored_changes_nothing` |
| 3 | High | A body echoing the history it had read stored every entry a second time (the legacy views send `[...history, new]`) | Only entries the dossier does not already have are written | API test `History_sent_back_as_it_was_read_is_not_stored_again` |
| 4 | High | `POST /api/markets/project/{id}/create` repeated (double click, retry) created a second market and orphaned the first with its contract | Lots that already have a market are skipped | API test `Creating_the_markets_of_a_dossier_twice…` |
| 5 | High | Creating a dossier with documents was retried automatically up to 3 times on a network error: a lost answer created the dossier twice | Sent once; the user is told and decides | Code review; existing store tests pass |
| 6 | High | `appsettings.json` carried a developer database as the default connection string: a production start with a missing variable would have used it | No default; the API refuses to start, naming every missing mandatory setting. The development value moved to `launchSettings.json` | 15 guard test cases; run by hand in `Production` |
| 7 | Medium | No health or readiness endpoint; a database outage, a skipped migration and an API bug all looked like "500" | `/health/live`, `/health/ready` (database reachable, schema current, documents folder writable), web `/api/health` and `?deep=1`; database failures answered `503`, not `500` | 3 API tests; probed on the running stack |
| 8 | Medium | No controlled way to apply migrations (the `dotnet-ef` tool does not restore on this machine; earlier migrations were applied by hand-written SQL) | `sigao.api --migrate` / `--migrate --dry-run`: refuses a missing database or one migrated by a newer release | API test; dry run, apply and re-run on `SIGAO_DB_RUN` |
| 9 | Medium | No backup or restore procedure | `scripts/ops/Backup-SigaoDatabase.ps1`, `Restore-SigaoDatabase.ps1` | Run for real: backup, verify, restore under another name, `DBCC CHECKDB`, row counts, drop |
| 10 | Medium | Calls from the web server to the API had no time limit: an API that never answers left pages loading for ever | 60 s limit (`API_TIMEOUT_MS`) | Code review |
| 11 | Medium | The web server silently fell back to `http://localhost:5010/api`, and a build made for one API could be started against another | `API_URL` required in production and compared with the build at start | 8 unit tests; build + start |
| 12 | Medium | Workflow refusals (`{ error: { code, message } }`: role not allowed, dossier incomplete) reached the user as a generic message | The French reason is shown | Code review; e2e (the stale message is one of them) |
| 13 | Low | `/dao/new` animated an upload progress bar on a timer while nothing was being uploaded | Removed | Unit tests pass |
| 14 | Low | Placeholder endpoints: `GET /` answered "Hello from SIGQO test API"; Swagger titled "My API"; an SSE heartbeat stream no client uses held a connection per caller | Neutral root answer, title fixed, stream removed | API tests pass |
| 15 | Low | Web image: Node 20 (end of life), environment files copied into a build layer, no health check, container named `sigao_test` | Node 22, `.env*` excluded, `API_URL` as a required build argument, `HEALTHCHECK` | **Not built: Docker is not installed on this machine** |
| 16 | Low | `Project.UpdatedAt` never changed after creation | Set on every save | API test |

Also: request-size and header-time limits on Kestrel, a 30 s database command time-out, 30 s graceful shutdown,
`X-Forwarded-Proto` and configurable trusted proxies, `Strict-Transport-Security` on the web responses, and
start-up warnings for settings that still look like a development machine (localhost front-end URL, Mailtrap SMTP,
relative documents folder, antivirus scan off, `AllowedHosts: *`).

## 2. Checks executed

| Check | Result |
|---|---|
| API build, Release, recommended analyzers | 0 warnings, 0 errors (baseline: 1 warning, fixed) |
| API tests (real host, real SQL Server) | **259 / 259 pass** (baseline 231; 28 new) |
| NuGet vulnerability scan, transitive | none |
| Web type check | pass |
| Web lint | 0 errors, 43 warnings (`no-explicit-any`, unchanged from baseline) |
| Web unit tests | **961 / 962 pass**; the failure is `design-tokens.arch` (12 spacing/arbitrary-value classes), failing before this work. One earlier run showed a second failure that did not recur and was not identified |
| Dependency rules | pass |
| `npm audit --omit=dev` | 0 vulnerabilities |
| Web production build | pass |
| Bundle budget per route | **fails, 20 routes over budget, identical on the committed code** (sizes within 0.2 kB) |
| e2e on the production build (`next start`) + API: full DAO journey ST → SM → CE → SB → publication → award → contract → service order | pass |
| e2e: stale save; auth (4 roles); CSP on every role's pages; uploads; forms; document previews | 25 pass. The journey and preview specs needed their selectors and timing updated to the current screens first |
| Backup → verify → restore → consistency check | pass on `SIGAO_DB_RUN` (73 dossiers, 236 documents) |
| Migration dry run → apply → re-run | pass on `SIGAO_DB_RUN` |

Not executed: Semgrep, gitleaks and CodeQL (CI only), the k6 load test and Lighthouse budgets, the accessibility
e2e suite, the visual-regression suite, Docker image build.

## 3. What changed on this machine

- `SIGAO_DB_RUN` received the migration `20261114180000_ProjectsRowVersion` (one added column). A backup taken just
  before is in the instance's backup folder: `SIGAO_DB_RUN-20261114-181815.bak`.
- The e2e runs created eight test dossiers ("E2E …") and their documents in `SIGAO_DB_RUN`.
- `dotnet run` without a launch profile now needs `ConnectionStrings__DefaultConnection`.

## 4. Remaining issues

**High**
- HTTPS, the reverse proxy and its forwarded headers are not in the repositories and are unverified. Until the proxy
  overwrites `X-Forwarded-For`, the per-address sign-in limit can be evaded (the global ceiling still applies).
- Uploads are not scanned unless `DocumentManagement:EnableVirusScan` is turned on, and that path was only ever
  tested behind an opt-in flag.
- The production `Jwt:SecretKey`, database account and SMTP relay do not exist yet.

**Medium**
- "SGF synchronisation" is named in the brief; neither repository contains any SGF code, configuration or reference.
  There was nothing to audit: it is either not built or lives elsewhere.
- The brief mentions a Prisma schema; the application uses EF Core migrations. Reviewed as such.
- A session lasts 24 h with no refresh; logging out ends it on every device.
- After a refused stale save, an editable draft form keeps what the user typed; a second, deliberate submit applies
  it over the other change. Decisions (validate, return, sign…) are not affected.
- Automatic DAO and market references are generated by counting, then protected by a unique index: two simultaneous
  generations give one of the users an error to retry, never a duplicate.
- Bundle budgets fail on the committed code; either the budgets or the bundles need a decision.
- The CI pipelines are marked "PROPOSED" in their own headers and have never run.

**Low**
- `design-tokens.arch` test failure (12 classes) and 43 `any` warnings.
- `GET /api/data/all` returns everything in the caller's scope in one answer and no page uses it.
- Legacy execution/reception/payment views (outside the product's workflow) still carry simulated values.
- Log files are written relative to the start folder unless configured otherwise (`Docs/DEPLOYMENT.md` §7).

## 5. Not reviewed in this round

Covered by earlier audits and re-run through their tests, but not re-read line by line here: document permission
rules, user management, the alert rules, list paging and filters, and the visual design. No load test was run
against the new transaction and health checks.

## 6. Before the first production release

Follow `Docs/DEPLOYMENT.md`; its section 8 is the list of what must be set up and proven on ONSSA's server:
proxy and certificate, Windows services under a dedicated account, a database account limited to SIGAO, secrets,
a real password-reset e-mail, the EICAR upload test, off-server backups and one restore test there.
