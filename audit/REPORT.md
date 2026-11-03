# SIGAO security and correctness audit — 2026-11-03

Scope: `SIGAO-API` (ASP.NET Core 9, EF Core / SQL Server, branch `test-prod` @ `9945972`) and `SIGAO-3`
(Next.js 15.5, branch as checked out). Fixes are on branch `audit/security-2026-11` of SIGAO-API,
**uncommitted**. Regression tests are in `tests/Sigao.Api.Tests/Security/`.

Status legend: **CONFIRMED** = reproduced by a test against the real API and a real SQL Server database (the
project's own `ApiFactory` host). **SUSPECTED** = reasoning only; the entry says what would confirm it.

## 0. Second pass (same day): open items closed

| ID | Change | Where |
|---|---|---|
| SEC-08 variant | Project masters: `GET {id}`, `PATCH {id}`, `direction/{id}`, `division/{id}` apply the caller's scope; a master cannot be moved into a division outside it | SIGAO-API `ProjectMastersController` |
| SEC-01b | `GET divisions/{id}/users` only for a division in the caller's scope | SIGAO-API `DivisionsController` |
| Hardening | Login, forgot-password and reset-with-token rate limited per client IP (`Security:AuthRateLimitPerMinute`, default 10); CORS admits only `Frontend:BaseUrl` and `Security:AllowedCorsOrigins` (was any origin); forwarded IP trusted from loopback only | SIGAO-API `Program.cs`, `AuthController` |
| SEC-12 | CONFIRMED (json-2-csv 5.5.10 emitted `=HYPERLINK(...)`, `+1+1`, `@SUM(1)` raw); text cells starting with `= + - @ tab CR` get a leading apostrophe | SIGAO-3 `src/lib/export-utils.ts` |
| DEP-01 | `next` 15.5.18 → 15.5.29 (critical advisory gone); `npm audit fix`; unused `zod` removed. `npm audit --omit=dev`: 20 issues (1 critical, 7 high) → 11 (0 critical, 1 high) | SIGAO-3 `package.json` |

## 0b. Third pass: the remaining open items

| ID | Change | Where |
|---|---|---|
| SEC-10 | **Server-side role rules** for `PATCH /api/projects/{id}` (`Services/WorkflowWriteGuard.cs`): each role may set only the DAO stages its view sets (ST, SM, CE, SB; SOR/TP/others none); publish/sign/commission and bids/awards are SM-only; market creation SM; contract fields by signatory (`signedByST` ST, `budgetApproved` SB, the rest SM); Admin unrestricted. Only *changes* are checked. A stage change with no history entry now writes a `STAGE_CHANGED` one. Refusals are 403 `WORKFLOW_PERMISSION_DENIED`. | SIGAO-API |
| SEC-08 variant | Project-master **creation** requires a division in the caller's scope | SIGAO-API |
| Token storage | The JWT now lives only in an **HttpOnly, SameSite=Strict** cookie set by the server (`/api/auth/login`, cleared by `/api/auth/logout`); the page holds an unsigned placeholder with the same expiry, and `src/middleware.ts` replaces any `Authorization` header on `/api/*` with the cookie's token | SIGAO-3 |
| DEP-01 | `overrides` for the PostCSS copy bundled in Next 15 and for `uuid` under `exceljs`; `npm audit --omit=dev`: **0 critical, 0 high**, 8 moderate | SIGAO-3 |

**How SEC-10's rules were derived (please review):** from the stage each role view sets (`*-dao-view.tsx`) and from the
role performing each step in `ProjectWorkflowTests.A_DAO_from_draft_to_execution`. With the guard on, all 22 role steps
of that walk, draft → contracting → every contract signature, still return 204 (the walk's later steps and its
snapshots fail on the pre-existing date issue, below). The rules are a table at the top of `WorkflowWriteGuard.cs`;
the product owner should confirm it, especially `ST → EXECUTION/RECEPTION/LIQUIDATION/CLOSED`, which come from the
ST view and are not exercised by any test. Not covered: a role editing DAO text fields, lots in a later stage, or
`execution`/`payment` data (not persisted by this endpoint).

**Token storage, verified end to end** (real API + Next production build, throwaway database): login returns the user
and a placeholder; the JWT is in a `HttpOnly; SameSite=strict` cookie and appears nowhere in the response body; calls
with the cookie alone return 200; no cookie → 401; a placeholder or forged `Authorization` header is ignored; logout
expires the cookie. Deployment notes:
- People already signed in keep their old JS-readable cookie and localStorage token until they log in again. Rotating
  `Jwt__SecretKey` (SEC-02) logs everyone out, which also fixes that.
- The cookie is `Secure` when the request is HTTPS (or `X-Forwarded-Proto: https`); on plain HTTP it is not.
- **Rate limiting is per client IP taken from `X-Forwarded-For`.** Next sets that header from the socket address but
  passes a client-supplied one through unchanged, so a client reaching Next directly can spoof it and dodge the limit.
  Put a reverse proxy that overwrites `X-Forwarded-For` in front of Next, or treat the limit as best effort. Account
  lockout (5 failures) still protects each account.

**Still open / accepted:**
- 8 moderate npm advisories in `exceljs`'s `archiver`/`glob`/`minimatch` chain (write-only zip handling; the audit's fix
  is a breaking downgrade) and the `next` range flag.
- The 5 backend tests that fail on the untouched baseline: the R16 date check (commit `1ef8368`) made server-clock
  "today" the earliest allowed action date, and those tests use fixed April 2026 dates. Fix the dates in
  `ProjectApi.History` and re-verify the snapshots deliberately; I did not re-accept them.

Tests: SIGAO-API 69 pass, 5 baseline failures; SIGAO-3 610 pass; `next build` succeeds.

## 1. Summary

| ID | Finding | Severity | Status | Fix |
|---|---|---|---|---|
| SEC-01 | Any signed-in user can take over an Admin account: User entities (password hash, **plaintext reset token**) are serialized by several endpoints | **Critical** | CONFIRMED | Fixed |
| SEC-02 | JWT signing key committed in `appsettings.json` and accepted in every environment; the perf environment used it | **Critical** if production uses it | CONFIRMED (code + perf env); production SUSPECTED | Guard added; **key rotation is on you** |
| SEC-10 | Workflow enforced only in the UI: any in-scope role (e.g. TP) can publish, award or sign through `PATCH /api/projects/{id}`, and no history entry is written | **High** | CONFIRMED | **Open** (needs a role × stage matrix) |
| SEC-05 | Documents ignore project scope: any user lists, searches, downloads and uploads documents of any direction | High | CONFIRMED | Fixed |
| SEC-04 | Path traversal in upload: `DaoId` is used as a folder, so files are written anywhere the service account can write | High | CONFIRMED (+ fuzz) | Fixed |
| SEC-09 | Markets (awardee, amounts) of any project readable, and markets creatable on any project | Medium | CONFIRMED | Fixed |
| SEC-03 | `/uploads/documents/*` served by static files without authentication | Medium | CONFIRMED | Fixed |
| SEC-06 | Notifications: no ownership checks; the sender (`actorId`) is whatever the client says | Medium | CONFIRMED | Fixed |
| SEC-07 | `GET /api/data/all` returns every user and every notification to any role | Medium | CONFIRMED | Fixed |
| SEC-08 | `DELETE /api/projectMasters/{id}` open to every role (Admin guard dropped in `d24f867`); variant: an ST edits another direction's project master | Medium | CONFIRMED | Delete fixed; **variant open** |
| SEC-11 | A deactivated or deleted user keeps full access for up to 24 h | Medium | CONFIRMED | Fixed |
| SEC-01b | `GET /api/divisions/{id}/users` lists any division's members (names, e-mails, roles) | Low | CONFIRMED | **Open** |
| SEC-12 | CSV export without formula neutralisation (`json-2-csv` default) | Low | SUSPECTED | Not fixed |
| DEP-01 | `next@15.5.18` in range of a critical App Router / Server Actions DoS advisory; app uses server actions | High (availability) | CONFIRMED in range, not reproduced | Upgrade |

Test results (SIGAO-API, `dotnet test`, SQL Server Express 2025 local):

- Unpatched (`test-prod`): all 15 security tests written at first **fail** (each reproduces its finding).
- Patched: **54 passed, 3 skipped, 5 failed**. The 3 skips are the open items (SEC-10, SEC-08 variant,
  SEC-01b), each confirmed failing before being skipped. **The 5 failures exist on `test-prod` before any
  change** (4 Verify snapshot mismatches + `A_DAO_from_draft_to_execution`: "Sequence contains no matching
  element"). Diffing the received snapshots before and after the patch shows the only change is the removed
  credential fields.

## 2. Context and threat model (Step 1, abridged)

ONSSA procurement workflow: DAO → validation → publication → bids → award → contract → execution → liquidation.
Seven roles, each scoped to directions/divisions via `UserProjectAccess`. The Next.js app is a thin client
(`/api/*` rewrite to the API); **all authorization lives in the API**. Production per `perf/PHASE0.md`: one
Windows server running API, Next.js and SQL Server Express.

Attacker model: (1) an authenticated low-privilege insider (TP/SOR in one division) wanting other directions'
tenders or to steer an award — the primary threat; (2) an unauthenticated network attacker; (3) a user uploading
hostile files. Out of scope: malicious Admin, host/DB compromise.

Review order: documents (P1) → object/function authz across controllers (P2) → auth lifecycle (P3) → workflow
transitions (P4) → config, secrets, dependencies, frontend (P5).

## 3. Findings

### SEC-01 — Admin account takeover through serialized credential state — Critical, CONFIRMED, fixed

- **Location:** `Models/User.cs` (no `[JsonIgnore]` on `PasswordHash`, `PasswordResetToken`, …), serialized by
  `GET /api/divisions/{id}/users` (`Repositories/DivisionRepository.cs:30`), `GET /api/notifications/{id}`,
  `GET /api/notifications/project/{projectId}` (`Repositories/NotificationRepository.cs` `.Include(n => n.User)`),
  and `GET /api/projects/{id}/dao-detail` (the characterization snapshot
  `ProjectReadTests.Create_then_every_single_project_shape.verified.json` records the hashes). The reset token was stored in
  plaintext (`Services/AuthenticationService.cs` `ForgotPasswordAsync`).
- **CWE:** CWE-200, CWE-640, CWE-312.
- **Severity:** Critical. Any account, three requests, full Admin.
  1. Call anonymous `POST /api/auth/forgot-password` with the Admin's e-mail.
  2. Read the token from a division or notification response.
  3. Call `POST /api/auth/reset-password-with-token`.

  The bcrypt hashes of every user are exposed too.
- **Evidence:** `A_low_privilege_user_cannot_take_over_an_admin_account` logs in as the Admin with the attacker's
  password (HTTP 200) on `test-prod`. `Credential_material_never_leaves_the_api` covers the three endpoints.
- **Fix:**
  - `[JsonIgnore]` on the five credential fields of `User`.
  - The reset token is stored as SHA-256 and looked up by hash (instead of loading every user).
  - `The_emailed_reset_token_still_works_once` checks the legitimate flow still works and the token is single-use.
- **Tests after fix:** pass.
- **Open variant (SEC-01b, Low):** `divisions/{id}/users` still lists any division's members (no credentials).
  Test `Division_members_are_listed_only_within_scope` (skipped, fails on current code).

### SEC-02 — Committed JWT signing key accepted in every environment — Critical if used in production

- **Location:** `appsettings.json` `Jwt:SecretKey`; `Program.cs` (no environment check).
- **CWE:** CWE-798, CWE-321.
- **Severity:** Critical if production uses this key: anyone with the repository mints an Admin token (HS256).
- **Evidence:**
  - The JWT committed in `perf/` (commits `4611daf`, `7c9a36b`) verifies with the committed key, so at least the
    perf environment, run with `--environment Production`, used it.
  - Whether production does is **not verified**: I did not have production config. To confirm, check whether
    production sets `Jwt__SecretKey` (environment variable or `appsettings.Production.json`).
  - `The_api_refuses_to_start_outside_development_with_the_committed_jwt_key` fails on `test-prod`.
- **Fix:**
  - Startup refuses the placeholder (or a key under 32 characters) outside Development/Testing.
  - The proposed perf pipeline now passes a throwaway key per run.
- **Your action:**
  1. Generate a new key.
  2. Set it as `Jwt__SecretKey` in production.
  3. Restart. This invalidates every outstanding token, which is intended.

  Also rotate the Mailtrap credentials in `appsettings.json` (sandbox, low impact).

### SEC-10 — Workflow integrity enforced only by the UI — High, CONFIRMED, open

- **Location:** `Controllers/ProjectsController.cs` `Update` → `Services/ProjectService.cs:234` →
  `Services/ProjectPropertiesService.cs` (sets `Dao.Stage`, `AwardedBidId`, `DaoSigned`, contract signatures with
  no role check). `WorkflowPermissionService` is only an advisory endpoint, never consulted on writes.
- **CWE:** CWE-602, CWE-863, CWE-778.
- **Severity:** High. Any role in the project's direction can move a DAO's stage, choose an awarded bid, or mark
  contracts signed.
- **Evidence:** TP sent `PATCH` with `dao.stage = PUBLICATION`: HTTP 204, stage changed, and the history count
  stayed 1, so the change is invisible in the audit trail. Test
  `A_read_only_role_cannot_move_a_dao_through_the_workflow` (skipped until fixed).
- **Proposed fix:** a server-side table of `(role, from-stage) → allowed to-stages` plus field-level ownership,
  checked in `ProjectService.UpdateAsync` before `UpdateProjectProperties`. For example, only SM writes
  `AwardedBidId`, and only the signatory role writes its own `SignedBy*`. Also author a history entry for every
  stage change, server-side, whether or not the client sends one. The matrix is currently implicit in the role
  views under `SIGAO-3/src/app/dao/[id]/components/*-dao-view.tsx`. I did not invent it: **the product owner
  must confirm it**.

### SEC-05 — Documents bypass project scope — High, CONFIRMED, fixed

- **Location:**
  - `DocumentsController` `GetDocumentsByDaoId`, `SearchDocuments` and `UploadDocument` (no scope check).
  - `Services/DocumentPermissionService.cs` `CanReadDocumentAsync`: "All users can download/read documents
    regardless of ownership", with no scope check either.
- **CWE:** CWE-639, CWE-862.
- **Severity:** High. Every tender document of every direction (CPS, RC, notes, contracts) is listable,
  searchable and downloadable by any account. Uploads attach to any DAO.
- **Evidence:** `Documents_of_another_direction_are_neither_listed_nor_downloadable` (ST of direction B).
- **Fix:**
  - New `Utilities/ProjectScope.cs` applies the same rule as B15, through
    `IProjectRepository.ResolveProjectIdAsync` (project, DAO or market id → project).
  - It is used by upload (unknown id → 400), list and download.
  - Search filters by the caller's projects inside the query, so paging counts stay right.
  - Latent bug fixed alongside: a denied download returned 500 (`PERMISSION_ERROR` was not mapped).
- **Product decision to confirm:** if cross-direction reading of documents is intended, revert the read half. The
  project endpoints say it is not.

### SEC-04 — Path traversal / arbitrary file write on upload — High, CONFIRMED, fixed

- **Location:** `DocumentsController.UploadDocument` → `FileStorageService.StoreFileAsync(file, request.DaoId)` →
  `Path.Combine(StoragePath, directory)`.
- **CWE:** CWE-22, CWE-73.
- **Severity:** High. Any role writes a file of chosen content and extension into any folder the service account
  can write: `..\..`, or a rooted path, which makes `Path.Combine` drop the root.
  - The file is written **before** the request fails with 400, so it stays.
  - `BlockedFileExtensions` is configured but never enforced, and the MIME check trusts the client's
    `Content-Type`.
  - The random 8-hex suffix in the file name limits direct execution.
- **Evidence:**
  - `An_upload_cannot_be_written_outside_the_storage_root`: files landed in `%TEMP%\sec04-abs-…` and
    `bin\uploads\sec04-escape-…`.
  - `StorageFolderFuzzTests` (3,000 seeded inputs) found escapes on unpatched code: `C:\%2e%2e\…`, `%TEMP%\…`,
    drive-relative `C:a`, and a UNC attempt.
- **Fix:**
  - The controller requires `DaoId` to be a known project or DAO in scope.
  - `StoreFileAsync` rejects rooted folders and any folder whose full path is not exactly root + folder.
  - Fuzz and regression tests pass.
- **Not fixed (hardening):** enforce an extension allowlist server-side and sniff content, rather than trusting
  `Content-Type`.

### SEC-09 — Markets out of scope — Medium, CONFIRMED, fixed
`MarketsController` (all three actions); CWE-639. Awardee identity and amounts of other directions; market
creation on any project. Test `Markets_of_another_direction_are_out_of_reach`. Fix: `ProjectScope` on each
action.

### SEC-03 — Uploaded files served without authentication — Medium, CONFIRMED, fixed
`Program.cs` `UseStaticFiles(… RequestPath = "/uploads/documents")`, before authentication; CWE-306/862.
- **Severity:** Medium. URLs are not guessable (timestamp + 32 random bits), but they were handed to every
  user through SEC-05. They live in logs and history, and they keep working after the user is deactivated.
- **Test:** `Stored_files_are_not_served_without_authentication`.
- **Fix:** remove static serving. The frontend already downloads through `/api/documents/{id}/download`, and
  `window.open(doc.url)` is only a fallback for documents without an id. Check none remain in production data.

### SEC-06 — Notifications IDOR and spoofed sender — Medium, CONFIRMED, fixed
`Controllers/NotificationsController.cs`; CWE-639, CWE-345. Any user reads all notifications, reads, edits and
deletes anyone's, and sends one "from" any user (e.g. a fake Admin approval). Test
`Notifications_belong_to_their_recipient_and_carry_the_real_sender`. Fix:
- `GET /` is Admin-only; the frontend uses `my-notifications`.
- Recipient-or-Admin on `{id}`, PATCH, `mark-read` and DELETE.
- Scope check on `project/{id}`, which returns only your own notifications.
- POST requires the project in scope, and the server sets `actorId`.

### SEC-07 — `/api/data/all` over-exposure — Medium, CONFIRMED, fixed
`Controllers/DataController.cs`; CWE-200. Fix: same scope as `/api/users` and `my-notifications`. Test
`Data_all_returns_no_more_users_than_the_scoped_user_list`.

### SEC-08 — Project master delete open to all roles — Medium, CONFIRMED, delete fixed, variant open
`Controllers/ProjectMastersController.cs`; CWE-862, a regression from `d24f867` (2025-08-07), which removed
`[RequireRole("Admin")]`. Test `Only_an_admin_deletes_a_project_master`. Fix: restore the guard (the UI has no
delete button).
**Open variant:** `GET {id}`, `direction/{id}` and `division/{id}` are unscoped, and an ST of direction B can
`PATCH` direction A's project master. Test `An_st_edits_only_project_masters_in_scope` (skipped; fails on
current code).

### SEC-11 — Deactivated users keep access — Medium, CONFIRMED, fixed
`Program.cs` JWT events; CWE-613. Fix: `OnTokenValidated` rejects tokens of inactive or deleted users, with one
primary-key lookup per request. Re-run the perf budget (`perf/ci/api-budget.sh`) to confirm it holds. Test
`A_deactivated_user_loses_access_immediately`.

### SEC-12 — CSV formula injection — Low, SUSPECTED
`SIGAO-3/src/lib/export-utils.ts:15` calls `json2csv(data)` without `preventCsvInjection`. A DAO title like
`=HYPERLINK(...)` becomes a live formula when an Admin opens the CSV. Excel warns the user, hence Low.
- **To confirm:** `npm ci`, then
  `node -e "console.log(require('json-2-csv').json2csv([{t:'=1+1'}]))"` prints `=1+1` unescaped.
- **Fix:** upgrade `json-2-csv` (the audit flags its own `preventCsvInjection` option), then prefix
  `= + - @ \t \r` values with `'`.
- I did not run it: `node_modules` is absent, and installing it would have downloaded packages.

### DEP-01 — Dependencies
- **NuGet:** `dotnet list package --vulnerable --include-transitive` reports no known-vulnerable packages.
- **npm (`npm audit --omit=dev`, SIGAO-3):** 20 issues (1 critical, 7 high).
  - **`next@15.5.18`, critical:** an App Router DoS through Server Actions. The app has `'use server'` modules
    (`src/lib/api.ts`, `auth-actions.ts`, `project-detail.ts`, `session-bootstrap.ts`). Upgrade to the
    advisory's fixed release.
  - **Other direct dependencies:** `postcss` (high), `zod` (high), `json-2-csv` (moderate), `exceljs`
    (moderate, through `uuid`/`archiver`).
  - The rest are transitive build-time tools.

## 4. Suspected / hardening (not reproduced)

| Item | Where | What would confirm |
|---|---|---|
| No rate limiting on login and forgot-password; account lockout lets anyone lock any account | `SecurityMiddleware` commented out in `Program.cs` | 6 bad logins against a known e-mail → `LockedUntil` set |
| Login says "account inactive" or "locked" before checking the password (user enumeration) | `AuthenticationService.AuthenticateAsync` | Compare responses for unknown, inactive and active e-mails |
| CORS `AllowAnyOrigin` | `Program.cs` | Low with bearer tokens; restrict to the frontend origin anyway |
| JWT kept in `localStorage` and a JS-readable cookie (7 days vs 24 h token); any XSS means account takeover | `SIGAO-3/src/stores/auth-store.ts:195` | No XSS sink found (no `dangerouslySetInnerHTML`); move to an HttpOnly, Secure cookie |
| Error bodies echo `ex.Message` | most controllers | Trigger a DB error and read the 500 body |
| SignalR: any user joins any `upload-{id}` group | `Hubs/DocumentProgressHub.cs` | Upload ids are server GUIDs; low |
| Container: `npm install` (not `ci`), runs as root, `ignoreBuildErrors: true` | `SIGAO-3/Dockerfile`, `next.config.ts` | Supply chain and type-safety hygiene |
| `SA_PASSWORD` in `docker-compose.yml`, Mailtrap credentials in `appsettings.json`, an expired signed JWT in `perf/` | SIGAO-API | gitleaks (below) for the full list |

## 5. Variant analysis (Step 3)

Rules are in `audit/semgrep/sigao-security.yml`. **They were not executed**, because Semgrep isn't installed.
`audit/variants.py` implements the first rule and was run.

| Pattern / rule | Instances on `test-prod` | After fixes | Remaining true positives |
|---|---|---|---|
| `sigao-action-without-object-authorization` | 24 actions | 14 | `divisions/{id}/users` (SEC-01b); ProjectMasters `GET {id}`, `direction/…`, `division/…` (SEC-08 variant); ProjectMasters `PATCH` (role-guarded, so outside the rule, but unscoped). Directions/Divisions `GET {id}` are reference data (accepted). Documents `replace-file`/`download`/`DELETE`/`PATCH` and `projects/{id}/full` are guarded in the service layer (false positives) |
| `sigao-credential-field-serialized` | 5 fields on `User` | 0 on `User` | `SecurityOptions.MalwareScanningApiKey` (options class, never serialized) |
| `sigao-request-value-in-file-path` | 1 (`UploadDocument`) | 0 | `ReplaceDocumentFile` and `CreateWithDocuments` derive the folder from DB or server values; now also behind the `StoreFileAsync` guard |
| Workflow write without a role check (SEC-10) | All project-write fields | Unchanged | Needs the matrix; a rule is only useful once the guard method exists |

## 6. Tooling (Step 4)

**I ran:**
- `dotnet test` (with the new security and fuzz tests).
- `dotnet list package --vulnerable --include-transitive`.
- `npm audit --omit=dev`.
- A full-history grep for secrets in both repos, plus HMAC verification of the committed JWT.
- `perf/scripts/check_api_layers.py` (passes).
- `audit/variants.py`.

**You need to run these and send back the outputs (SARIF or JSON; redact secrets):**

```bash
# Secrets across full history (both repos)
gitleaks git --redact -v --report-format sarif --report-path gitleaks-api.sarif SIGAO-API
gitleaks git --redact -v --report-format sarif --report-path gitleaks-web.sarif SIGAO-3
```

```bash
# Static analysis
semgrep scan --metrics=off --config p/csharp --config p/secrets --config SIGAO-API/audit/semgrep/sigao-security.yml --sarif -o semgrep-api.sarif SIGAO-API
semgrep scan --metrics=off --config p/typescript --config p/react --config p/nextjs --sarif -o semgrep-web.sarif SIGAO-3
codeql database create codeql-api --language=csharp --source-root SIGAO-API --command "dotnet build sigao.api.csproj"
codeql database analyze codeql-api codeql/csharp-queries:codeql-suites/csharp-security-extended.qls --format=sarif-latest -o codeql-api.sarif
```

```bash
# Dependencies (OSV covers NuGet and npm lockfiles)
osv-scanner scan source -r SIGAO-API SIGAO-3
```

```bash
# Longer fuzz run of the storage-folder guard (managed code: no sanitizers apply)
SIGAO_FUZZ_ITERATIONS=500000 dotnet test SIGAO-API/tests/Sigao.Api.Tests --filter StorageFolderFuzzTests
```

**Fuzzing gaps:**
- The in-process fuzz exercises only the folder guard.
- Multipart parsing is Kestrel's, out of scope.
- File-content validation is not fuzzed (`EnableContentValidation` exists, but uploads don't call it).
- A coverage-guided harness (SharpFuzz + libFuzzer on `FileStorageService.StoreFileAsync` and
  `ConvertUrlToFilePath`) is the next step if you want one.

## 7. Verification plan (Step 6)

1. **CI:**
   - Wire `azure-pipelines.yml` (it is still "PROPOSED").
   - Run `dotnet test` with a SQL Server service container, so the `Security/` tests gate every PR.
   - Fail the build on any unskipped security test.
   - The 3 skipped tests are the open-items list: unskip each when fixed.
2. **Pre-existing failures:** fix the 5 baseline failures first. Otherwise CI stays red and security regressions
   hide among them. The `dao-detail` snapshot must be re-accepted: it no longer contains password hashes.
3. **After patching, re-run:**
   - `audit/variants.py` (expect the 14 listed, minus whatever you fix).
   - The three Semgrep rules.
   - The fuzz test at 500k iterations.
   - `perf/ci/api-budget.sh`, because SEC-11 adds a lookup per request.
4. **Production checks only you can do:**
   - Which `Jwt:SecretKey` production uses (SEC-02).
   - Whether production data has documents without ids that rely on `/uploads` URLs (SEC-03).
   - Whether `C:\inetpub` or any served folder is writable by the API's service account (worst case for SEC-04).
   - Whether files outside `uploads/documents` were written in the past: search the drive for
     `*_<10-digit timestamp>_<8 hex>.*`.
5. **Independent human review:**
   - SEC-10's role × stage matrix (product owner plus a second reviewer).
   - SEC-05's read policy (is cross-direction reading intended?).
   - SEC-01/SEC-02 incident response: assume hashes and reset tokens may already have been read by any user,
     so force password resets for Admins, rotate the JWT key, and review `ProjectHistory` for unexplained stage
     changes. Under SEC-10, though, silent changes leave no history.

## 8. Not checked, and why

- **Production configuration and topology:** not provided, so production exposure for SEC-02 and SEC-03 is
  inferred.
- **Frontend:** the tests were not run and the CSV lead not confirmed, because `node_modules` is absent and
  installing would download packages. No frontend XSS sink was found by grep, but that is not a full review.
- **SQL injection:** no `FromSqlRaw`/`ExecuteSqlRaw` with interpolated input was observed in the paths reviewed;
  CodeQL above would cover it systematically.
- **Git history:** a grep-based secret search only; gitleaks above is the authoritative run. The past fixes
  read were B15/B17/B20/R5/R16 and `d24f867`. No incident reports were provided.
- **Email:** `EmailService` and the reset link's host were not reviewed in depth, and no e-mail was sent during
  testing (the test fakes `IEmailService`).

## Appendix — correctness issues found in passing

- `RequirePermissionAttribute` reads `Permission` claims that `JwtService` never issues (commented out), so any
  endpoint using it denies every non-Admin.
- `ResetPasswordWithTokenAsync` loaded every user to find one token. It now queries by hash.
- The unpatched fuzz run left test files in `C:\%2e%2e\` and under `tests/Sigao.Api.Tests/bin/Debug/`. Delete
  `C:\%2e%2e` and run `dotnet clean`; my sandbox blocked the removal.
