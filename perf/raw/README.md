# Phase 1 — Raw material (baseline, 2026-10-30)

**Setup:** `SIGAO_DB_PERF` with 5,000 projects and 400 users (`../datagen`). API built in Release with the Production environment (`sigao-api-bench`, or `sigao-api-trace` for SQL logging). Web app from `next build` + `next start`. Everything runs on one 12-thread Windows machine with SQL Server 2025 **Express** (≤ 4 cores, ~1.4 GB buffer pool) and the .NET 10 runtime. k6 runs on the same machine, so it competes for CPU. Absolute numbers will differ from production; before/after comparisons on this setup are valid.

## What is where

| Material | Files | Produced by |
|---|---|---|
| Per-journey request waterfall (sequential → / parallel ∥), vitals, step times | `journeys/baseline/SUMMARY.md`, `journeys/baseline/*.json` | `scripts/journeys.mjs`, `scripts/summarize_journeys.py` |
| Browser performance traces (one per journey × role) | `journeys/baseline/*.trace.json.gz` (open in Chrome DevTools → Performance) | `journeys.mjs` |
| Per-request SQL: commands, time, sequential vs parallel, N+1 check | `journeys/baseline/API-TRACE.md`, `journeys/baseline/api-trace.jsonl` | `sigao-api-trace` + `scripts/summarize_api_trace.py` |
| Response sizes per role, directly from the API | `api-payloads.md` | `scripts/api_payloads.sh` |
| Bundle composition | `bundle/next-build-output.txt` | `next build` |
| Stepped load test 1→100 VUs with resource samples, knee | `load/baseline/SUMMARY.md`, `k6.csv.gz`, `os.csv`, `dotnet.csv`, `sqlwaits.tsv` | `load/k6-stepped.js`, `load/monitor.sh`, `scripts/summarize_k6.py` |
| SQL memory grants and the top query's plan | `load/baseline/sql-memory-grants.txt`, `top-grant-query.sql`, `.sqlplan` | DMVs after the load run |
| CPU profile at 50 VUs, hot methods and their callers | `load/flame-50vu/HOTSPOTS.md`, `CALLERS.md`, `api-50vu.speedscope.json.gz` (open at speedscope.app) | `dotnet-trace`, `scripts/flame_summary.py` |
| Table rows, sizes, reads/writes, missing indexes | `data-access-usage.txt` | DMVs |
| Module dependency graph | `architecture/web-deps.md` (+ `.json`), `architecture/api-deps.md` | dependency-cruiser 16.10.4, `scripts/api_deps_summary.py` |
| Change coupling from git history | `architecture/change-coupling-{web,api}.md` | `scripts/change_coupling.py` |

## Baseline against the Phase 0 budgets

Each cell is the median / p95 over 5 runs (warm-up excluded). **Bold** = over budget.

| Journey | Role | Key step | LCP (≤ 2.5 s) | INP (≤ 200 ms) |
|---|---|---|---|---|
| J1 login → dashboard | Admin | submit → dashboard settled **5,534 / 5,683 ms** | 404 / 412 ms (login page) | 16 / 24 ms |
| | SM | 918 / 1,006 ms | 396 / 424 ms | 16 / 24 ms |
| | ST | 741 / 810 ms | 408 / 424 ms | 16 / 24 ms |
| J2 `/daos` | Admin | load **8,731 / 9,041 ms**; typing in search 1,701 ms | **8,736 / 9,048 ms** | **560 / 624 ms** |
| | SM | 1,160 / 1,333 ms | 1,180 / 1,356 ms | 56 / 72 ms |
| | ST | 756 / 841 ms | 780 / 856 ms | 40 / 64 ms |
| J3 DAO detail → transmit to CE | SM | load 986 / 1,052; consult 3 docs 2,955 / 3,041; transmit 719 / 772 ms | 716 / 796 ms | 24 / 32 ms |
| J4 upload | ST | load 795 / 874; upload 146 / 195 ms | 488 / 572 ms | 48 / 56 ms |

**API p95 at 50 concurrent users: 403 ms, over the 300 ms budget.**

| VUs | req/s | p95 ms | API CPU (cores) | SQL CPU (cores) | machine CPU | GC pause | alloc |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 2.9 | 90 | 0.1 | 0.0 | 15 % | 0.4 % | 16 MB/s |
| 20 | 52 | 174 | 2.4 | 1.0 | 47 % | 10 % | 435 MB/s |
| 35 | 91 | 241 | 3.7 | 1.9 | 65 % | 15 % | 696 MB/s |
| **50** | **123** | **403** | 4.9 | 3.0 | 82 % | 19 % | 887 MB/s |
| 75 | 103 | 1,595 | 4.6 | 3.0 | 83 % | 20 % | 787 MB/s |
| 100 | 120 | 2,312 | 5.5 | 3.3 | 91 % | 22 % | 931 MB/s |

**Knee:**
- p95 more than doubles from the 1-VU baseline at **35 VUs**.
- Throughput peaks at **50 VUs** and then *falls*.

**What saturates:**
- **CPU across the whole machine.** The API's share is driven by allocation and GC.
- **SQL Server memory grants.** `RESOURCE_SEMAPHORE` waits total 7,100 s in the 35–100 VU half. The root projects query requests ~605 MB per execution and uses 6 MB.
- **SQL waiting on the API to read results.** `ASYNC_NETWORK_IO`: 1,670 s.

Per-endpoint p95 at 50 VUs:
- `projects`: 745 ms
- `my-notifications`: 687 ms
- `summary`: 655 ms
- `recent-history`: 465 ms

## Observations to carry into Phase 2 (evidence only, not yet classified)

1. **The same bootstrap chain runs on every hard page load.** It is mostly sequential: validate → password-status → directions → divisions → users → **projects (whole list in scope)** → projectMasters ∥ notifications. The DAO detail page loads the whole list to show one project, which is why an out-of-scope id shows "not found" rather than a 403. `password-status` runs 2–3 times per page.
2. **Payload size.** One project embeds its full history, markets, lots and bids. Admin `/projects` is 121 MB; SM is 9.8 MB; ST is 6.5 MB.
   - Indentation (`WriteIndented = true`) accounts for **26 %** of the bytes.
   - `/notifications/my-notifications/unread` returns **585 MB** for the busiest SM. The UI doesn't call it, but any user can.
3. **The Next.js Server Action hop.** All data calls go browser → Next server (`'use server'` `fetchFromApi`) → API, and back as RSC. For Admin, `/projects` takes ~1.9–2.5 s at the API and ~4.3 s in the browser; `/projects/summary` takes ~1.7–2.1 s at the API and ~4.3 s in the browser. Admin `/daos` runs `projects` and then `summary` **sequentially**: 8.7 s.
4. **SQL is a minority of server time when unloaded.** `/api/projects` is 57 ms of SQL in a 203 ms request (median, all roles). Under load it is dominated by **memory-grant queueing**. The root query sorts wide rows: 6 joins including all `Users` columns (`nvarchar(max)`), and 8 Sort operators. Desired grant is 742 MB; required is 4 MB.
5. **API CPU at 50 VUs:**
   - GC ≈ 30 %; finalizers 13 %.
   - `Monitor` contention 12 %, almost all inside `SqlDataReader.ReadAsync` under EF's buffered reader, which is the async large-value read path.
   - `DynamicMethod.CreateDelegate` 10 % inside EF materialisation during `LoadAsync`. The cause is not yet identified.
   - Change tracking on read paths: 5 %.
6. **Bundle size is not the problem.** First-load JS is 103–218 kB per route. The Admin `/daos` INP of 560 ms comes from rendering and filtering 5,000 rows on the client: 4.2 s of long tasks and a 262 MB heap.
7. **Index hints.** The missing-index DMV suggests `Notifications(UserId)` with includes (74 % impact) and `Projects(DivisionId)` / `Projects(DirectionId)` with includes.
8. **Architecture:**
   - **Frontend import cycles.** 27 cycles, all through `lib/types.ts` → `lib/document-ownership-context.tsx` (a React context) → `stores/auth-store.ts`.
   - **Duplicated role views.** The six role-specific DAO views are the top change hotspots and co-change heavily: `sor-dao-view` and `tp-dao-view` changed together in all 24 commits that touched either.
   - **Backend layering.** It is mostly clean. Six services use `AppDbContext` directly instead of the repositories.

## Data access patterns

- **Read-heavy.** The workload mix produced ~0 writes per 1,000 reads. Under the scripted journeys, 50 of 624 API calls were writes: logins, one stage transition and one upload per run. The real production ratio is unknown (see questions).
- **Hot keys:**
  - `UserProjectAccess`, `Users`, `Directions` and `Divisions` are read on almost every request (116k / 109k / 74k / 80k index reads in this session). They are reference or authorization data that rarely changes.
  - Data volume concentrates on high-scope users: Admin, and the busiest SM (689 projects in scope, 2.3k notifications).
- **Growth:** modelled, not measured. The generator assumes ~1,700 projects per year, weighted to recent months. The largest tables are history (114k rows, 163 MB) and notifications (104k rows, 143 MB); both grow linearly with workflow activity.
- **How stale each data type may be:** still to be confirmed (see questions).
