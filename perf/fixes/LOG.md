# Phase 3 — Local fixes, one per commit

## How each fix is checked

1. **Equivalence.** Using `scripts/api_snapshot.py`, compare 152 responses: 11 list endpoints and 4 per-project endpoints across 8 users in every role. The reference is taken on HEAD and the candidate on the fix, each on a freshly rebuilt `SIGAO_DB_PERF` with a fresh API. Bodies are compared as parsed JSON with object keys sorted; array order is compared. Only login stamps are blanked. A fix is kept only with **0 differences**.
   - The harness was validated on unchanged code: two independent rebuilds gave 152/152 identical responses, once generator timestamps were made tie-free. Tied `CreatedAt` / `UpdatedAt` values made list order depend on the query plan.
2. **Performance.** `load/bench50.sh` runs 30 s of warm-up, then 50 VUs for 180 s, with a seeded k6 page mix (`randomSeed`). It runs on a fresh DB and a fresh API. **Noise on HEAD over 3 runs:**
   - p95: 354 / 371 / 389 ms (median 371)
   - req/s: 129.3–130.1

   A gain counts only if both runs fall outside that band. Before the k6 mix was seeded, the same test spread from 365 to 672 ms (`raw/load/head-unseeded-*`).
3. **Test gate.**
   - Vitest: 45/45, run with `NODE_OPTIONS=--no-webstorage`. Node 25's built-in `localStorage` shadows jsdom's; without the flag, 30 tests fail on unchanged HEAD.
   - Playwright e2e against the perf DB (`SIGAO-3/.env.test.local`): 5 pass. `full-journey` fails at "SM signs the DAO" on unchanged HEAD too: the spec predates the `VALIDATION_ESTIMATION_SB` step. It must keep failing at the same step and nowhere earlier.
   - The API builds.

## Results

Two runs per fix. Columns are p95 and req/s at 50 VUs, then per-endpoint p95 for the endpoints the fix targets.

| Fix | Commit | Equivalence | p95 ms (runs) | req/s | Targeted endpoints p95 ms | Verdict |
|---|---|---|---|---|---|---|
| HEAD (reference) | 858188a | — | 371 (354, 371, 389) | 129.9 | projects 668–727, summary 677–698, my-notifications 616–693, recent-history 396–613 | — |
| **L3** narrow root projects query; references loaded by their own queries | 61743eb | 152/152 identical | **282** (289, 275) | 133.8 | projects 580–588, summary 509–588, my-notifications 509–548 | **kept**: outside the noise band in both runs |
| L3 refinement: track only the referenced users/directions/divisions/masters (as the Includes did) | 37ea44e | 152/152 identical | 296 (1 run) | 133.8 | — | **kept**: correctness; no change beyond noise |
| **L1** id-only access checks for `my-notifications` and non-admin `recent-history` | d71eac8 | 152/152 identical | **167** (163, 170) | 146.1 | my-notifications **59–60**, recent-history 321–326, projects 475–492, summary 406–465 | **kept**: outside noise in both runs |
| **L2** `/projects/summary` from one projection query + lot budgets instead of the full graph | 490c876 | 152/152 identical | **120** (120, 120) | 147.4 | summary **58–59**, projects 445–471, my-notifications 49–50, recent-history 273–423 | **kept**: outside noise in both runs |
| L5 compact JSON (`WriteIndented = false`) | — | 152/152 identical (bytes −30 %) | 130 (130, 131) | 147.8 | — | **reverted**: no gain beyond noise, at the API or in the Admin browser journeys (see below) |
| **L8** `/daos` table follows the filters via `useDeferredValue` (SIGAO-3) | SIGAO-3 e98d501 | final UI unchanged; Vitest + e2e gate | INP SM **32** (was 80), ST 48 (was 56), Admin 752 (was 720) | — | J2 `/daos` only | **kept**: SM gain beyond noise, no regressions; Admin INP **not** fixed (see below) |
| **Unread** `my-notifications/unread` returns the unread subset of `my-notifications` (approved contract change) | *this commit* | other 152 responses identical; new output = `my-notifications` filtered to unread, count = DB count (4 users) | — | — | busiest SM: **585 MB / 821 ms → 36.6 KB / 146 ms** | **kept** (approved in the Phase 0 addendum) |
| L7 dedupe `password-status` | — | — | — | — | — | **not applied**: calls are 3–6 ms and mostly overlap others; no budget affected |
| L6 indexes on `Notifications(UserId)`, `Projects(DivisionId/DirectionId)` | — | — | — | — | — | **not applied**: after L1 `my-notifications` p95 is 50–60 ms and API p95 120 ms (budget 300); revisit if growth pushes it back |
| L4 no-tracking read paths | — | — | — | — | — | **not applied**: the repositories rely on tracking fix-up (lots, history, and the DAO titles found in L1); risk without a budget need |

### L3 details

- The root projects query's memory grant fell from **~605 MB to 3 MB**, and its average elapsed time from 583 ms to 4 ms (`raw/load/l3-1/sql-memory-grants.txt`).
- SQL Server CPU at 50 VUs fell from ~3.0 to ~2.4 cores.
- API CPU is unchanged at ~5.5 cores. The API now does the same work without waiting on SQL memory grants, so it's the next limit.
- **`my-notifications/unread`** is not covered by the harness: the UI doesn't call it, and the output is 585 MB. With the refinement below, the tracked set equals the old Includes again, so its output is unchanged too. Its own fix is pending the question in DIAGNOSIS.md.

### L3 refinement

L3 first loaded every Direction and Division (and, for Admin, every User and ProjectMaster). Other navigations resolve through whatever is tracked: the non-admin KPIs read `ProjectMaster.Division.DirectionId`, which was null whenever the master's division wasn't the division of an in-scope project. Tracking everything would have filled those values in, a behaviour change. Generated data can't show it, because masters always share their projects' division. The refinement tracks exactly the rows the Includes tracked.

### L1 details

- `my-notifications` and non-admin `recent-history` loaded the user's whole project graph (projects, DAOs, lots, bids, history) only to build a set of accessible project ids. They now run `GetAccessibleProjectIdsAsync`, which uses the same access predicate (shared with `GetByUserAccessAsync`) but selects only ids.
- **Hidden dependency kept intact.** The notification and history DTOs read `Project.Dao.Title`, but their queries never include `Dao`; the title appeared only because the side-loaded graph tracked every DAO in the same `DbContext`. `LoadDaosAsync` now tracks exactly the DAOs that reached the mappers through that side effect. The snapshots confirm it: all 56–1,204 notifications per user, and every non-admin history entry, still carry `projectName`. Admin's `recent-history` still has empty names, as before.
- Effect at 50 VUs: `my-notifications` p95 is 59 ms (≈ 530 ms after L3); API CPU fell from ~5.5 to ~4.4 cores; allocation fell from ~1,000 to ~765 MB/s; GC pause fell from 20 % to 14 %.
- **Existing behaviour observed, not changed:** non-admin `recent-history` with the default `limit=5` usually returns 0 items. It takes the 25 newest entries system-wide and then filters them to the user's scope.
- **Not done here:** non-admin KPIs (`ProjectService.GetProjectsForKpis`) also load the full graph. Its `DirectionId` depends on which divisions are tracked (see the L3 refinement), so an exact equivalent is more involved; it isn't on any measured journey's path.

### L2 details

- `summary` mapped the full project graph (lots, bids, history) down to about 20 fields. It now reads exactly those fields with one no-tracking projection, plus `(DaoId, EstimatedBudget)` for lots. Budgets are summed in C# from the same decimal values the old mapper summed, so number formatting can't change. Rows are ordered by `CreatedAt` in memory, which keeps the text columns out of a SQL sort and its memory grant.
- The null fallbacks are unchanged (`""`, `0`, `DateTime.MinValue`) and live in `ProjectMapper.ToProjectSummaryDto`. The entity-based summary mapper had no other callers and was removed.
- Isolated, Admin `summary` takes **0.10–0.15 s** (was 1.74–1.94 s), and the busiest SM's takes ~25 ms (`raw/load/l2-isolated-summary.txt`).
- At 50 VUs: API CPU ~3.5 cores (was ~4.4), allocation ~635 MB/s (was ~765), GC pause ~11 % (was ~14 %).

### L5 (reverted)

- **Content and size.** Equivalent (parsed JSON identical); bytes fell 30 % across the 152 responses, and Admin `/projects` went from 121.3 MB to 84.6 MB.
- **API at 50 VUs.** p95 130 / 131 ms vs 120 / 120 ms on L2: within noise. k6 discards bodies, and loopback transfer is cheap.
- **Admin J1/J2 in the browser** (`raw/journeys/l2-admin`, `raw/journeys/l5-admin`, bench API, 5 reps each). The Admin `projects` Server Action is **bimodal on both builds**: either ~3.8–4.0 s or ~4.8–5.0 s per run. Medians depend on which mode the runs land in: L2 `/daos` 8,636 ms (3 of 5 slow) vs L5 6,864 ms (all fast). Comparing fast-mode runs only, `projects` takes 3.83–3.97 s on L2 and 3.72–4.07 s on L5: **no difference**. Whitespace only affects text transfer and `JSON.parse`. The dominant costs are EF materialisation, RSC encoding of the parsed object in Node, and client decoding, none of which depend on whitespace.
- **Revisit with S1.** It would matter if the API and Next.js sit on separate machines with a slow link between them.

### L8 details (J2, 5 runs each, measured before and after on the same backend: `raw/journeys/pre-l8`, `raw/journeys/l8`)

| Role | INP before | INP after |
|---|---|---|
| Admin | 720 / 752 | 752 / 832 |
| SM | 80 / 88 | **32 / 40** |
| ST | 56 / 72 | 48 / 56 |

**Admin's per-interaction latencies explain why it didn't improve.**
- **First interaction:** the click and first keystroke drop from ~750 to ~190 ms.
- **Second keystroke:** it now takes 750–830 ms. The deferred render of the 5,000-row table is still one non-interruptible DOM commit (unmount, mount and ~700 ms of layout), and a keystroke 120 ms later waits for it.

Deferring moves the cost; it doesn't remove it. Reaching ≤ 200 ms for Admin means rendering fewer DOM rows, by either:
- **virtualising the table.** This is local: the table already sits in a fixed-height scroll area. But it adds a dependency and changes the DOM (find-in-page, row-counting tests).
- **filtering and paging on the server.** This is part of S2.

### `my-notifications/unread`

- **Before:** the endpoint returned the `Notification` entities themselves, after loading the user's whole project graph into the same context to check access. Each notification therefore serialised its project with DAO, lots, bids and history.
- **Now:** it returns the unread subset of `my-notifications` (`NotificationDto`), with the same access filter, actor and project names, and newest-first order.
- **Contract change**, approved: nothing in the UI uses this endpoint (`raw/unread-fix-check.txt`).
- **Test gate:** Playwright was not re-run for this commit. A parallel session was using the e2e suite and the shared servers, and the e2e suite doesn't reach this endpoint.
