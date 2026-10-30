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

| L3 refinement: track only the referenced users/directions/divisions/masters (as the Includes did) | *this commit* | 152/152 identical | 296 (1 run) | 133.8 | — | **kept**: correctness; no change beyond noise |

### L3 details

- The root projects query's memory grant fell from **~605 MB to 3 MB**, and its average elapsed time from 583 ms to 4 ms (`raw/load/l3-1/sql-memory-grants.txt`).
- SQL Server CPU at 50 VUs fell from ~3.0 to ~2.4 cores.
- API CPU is unchanged at ~5.5 cores. The API now does the same work without waiting on SQL memory grants, so it's the next limit.
- **Side note on `my-notifications/unread`:** the UI doesn't call it and the harness doesn't cover it. Its entity graph now has every Direction/Division tracked, not only the referenced ones, so its (already broken) 585 MB output may differ slightly. Its fix is pending the question in DIAGNOSIS.md.

### L3 refinement

L3 first loaded every Direction and Division (and, for Admin, every User and ProjectMaster). Other navigations resolve through whatever is tracked: the non-admin KPIs read `ProjectMaster.Division.DirectionId`, which was null whenever the master's division wasn't the division of an in-scope project. Tracking everything would have filled those values in, a behaviour change. Generated data can't show it, because masters always share their projects' division. The refinement tracks exactly the rows the Includes tracked.
