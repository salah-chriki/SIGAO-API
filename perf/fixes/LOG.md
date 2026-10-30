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
| **L2** `/projects/summary` from one projection query + lot budgets instead of the full graph | *this commit* | 152/152 identical | **120** (120, 120) | 147.4 | summary **58–59**, projects 445–471, my-notifications 49–50, recent-history 273–423 | **kept**: outside noise in both runs |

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
