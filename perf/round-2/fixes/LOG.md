# Round 2 — Phase 3: local fixes, one per commit

Gate for every fix: the test suites pass (web vitest, API xunit), characterization tests unchanged, and the gain
exceeds run-to-run noise (ranges don't overlap) in alternating runs on fresh data. Diagnosis: `../diagnosis/DIAGNOSIS.md`.

| Fix | Commit | What | Before | After | Verdict |
|---|---|---|---|---|---|
| D1 step 1 | SIGAO-3 `85c78ba` (tests `c780a60`) | `/daos` project filter memoised, options mounted only while open | Admin stage-filter step 574 / 733, 525 / 607 ms; long tasks 1.5–1.7 s / run | 368 / 372, 351 / 395 ms; long tasks 0.4 s | **kept** |
| D1 step 2 | SIGAO-3 `754e3b3` | options mounted in batches of 200 per frame after opening | Admin INP 416 / 432, 408 / 448 ms (opening the project filter) | **40 / 56, 40 / 56 ms**; long tasks 0.4 → 0.5–0.7 s (batches while the list fills) | **kept** |
| D3 | SIGAO-API `ca76330` | index `IX_ProjectHistories_CreatedAt` (additive migration, no query change) | `recent-history` 143–147 ms unloaded; grant 873 MB; 10,859 reads; p95 at 50 VUs 167–229 | **2–4 ms**; grant 0; 188 reads; p95 2–9 ms; 152 / 152 responses identical | **kept** |

| D4 part 1 | SIGAO-API `16f278b` | project-master lists read without joins + covering `IX_ProjectMasters_CreatedAt` | Admin 48–50 ms; grant 503 MB (others 93 MB); 50-VU p95 81–83 (Admin) / 12–26 | **27 ms**; grant **0** (others 16 MB); p95 35–51 / 9–15; 152 / 152 identical; grant waits at 100 → 600 VUs 10,291 → **3,385 s** | **kept** |
| D4 part 2 | — | summary query (213 / 155 MB grants) | — | — | **not done**: every endpoint within budget and grant waits no longer limit capacity; a query reshape for no budget gain (smallest change that meets the budget) |
| D2 | — | bundle budgets | +2.6 to +7.9 kB over | attributed (below) | **decision needed** |

## Re-diagnosis on the final code (SIGAO-3 `754e3b3`, SIGAO-API `16f278b`)

`../raw/journeys/TABLE-final.md`: sets F-v2off (J1–J4) and F-v2on (J1–J3, J5), 5 runs each, fresh data.

| Budget | Baseline (A / A2 / B) | Final (off / on) | Status |
|---|---|---|---|
| INP ≤ 200, Admin `/daos` | 168 / 208 · 184 / 208 · 176 / 216 (≈ 420 when opening the project list) | **56 / 56 · 40 / 56** | ✅ was ❌ |
| J1 Admin ≤ 2,500 | 997 / 1,057 · 990 / 1,028 · 963 / 1,042 | **853 / 941 · 833 / 877** | ✅ (faster) |
| Every other LCP / INP / journey | within | within (worst LCP: one 688 ms Admin `/daos` run; others ≤ 388) | ✅ |
| API p95 per endpoint at 50 VUs | ≤ 229 (Admin `recent-history`) | ≤ 174 (Admin `/daos` summary) | ✅ |
| J5 1 MB PDF painted ≤ 1,000 | 235 / 255 | 238 / 384 | ✅ |
| Bundle budgets (CI) | 3 routes over | unchanged (D2) | ❌ decision |

No journey is over a Phase 0 budget, so none goes on to Phase 4.

## D2 — what grew (`D2-attribution.md`, source maps of round 1's `4dfe247` vs HEAD, minified bytes)

| Growth | On | Source | Why it is in every first load |
|---|---|---|---|
| ~20 kB | every app page | Radix `AlertDialog` / `Dialog`, `react-remove-scroll`, focus-scope, `date-fns` `format` | the session-expiry warning (`session-watcher.tsx`, `b29f928`) is mounted on every page |
| ~16 kB | every app page | `page-skeletons.tsx` (all 14 page skeletons), building blocks, route skeleton, table | `ROUTE_SKELETONS` maps every route to its skeleton so the root `StoreProvider` and `withAuth` can show the right one at once (`9f1be49`) |
| ~11 kB | `/dashboard` | task inbox (`task-inbox.tsx`, `lib/task-inbox.ts`, `data-table`) | the paginated inbox (`71b8066`), page content |

Options: (a) re-baseline the CI bundle budgets to these sizes + 5 % (accept the features' cost; no user impact:
LCP 80–440 ms); (b) lazy-load the session-expiry dialog (~6–7 kB gzipped off every page; its 3 unit tests must
then wait for the dialog asynchronously); (c) also lazy-load the route skeleton map (risks a blank frame before the
skeleton, the thing it exists to prevent).

## D1 — Admin `/daos` INP

Measured with `journeys.mjs` J2 for Admin and SM, two alternating control / fix pairs of 5 runs, the control build
served from a copy of the previous build on :3001 (`../raw/journeys/phase3/D1-TABLE.md`, `D1-step2-TABLE.md`).

- **Found while measuring step 1:** J2 never opened the project filter. A step `open-project-filter` was added at
  the end of J2 (earlier steps unchanged). Opening it took ~420 ms INP on the original page as well, so the Phase 1
  baseline understated Admin `/daos` INP: 168–216 ms without opening the list, ~420 ms with it.
- Step 1 removed the cost from every other interaction; step 2 removed it from opening the list.
- SM unchanged within noise in all four pairs (INP 40–64 ms; opening its 230-option list 51–87 ms).
- Characterization tests (`c780a60`, written and passing before the change) pass unchanged; a test added in step 2
  checks a list longer than one batch ends up complete and in order.

## D3 — `recent-history`

- Equivalence: `scripts/api_snapshot.py` on 8 users (all roles), 152 responses incl. `recent-history` at the
  default limit and `limit=20`, on identically generated data before and after: **152 identical, 0 different**
  (`D3/snapshot-diff.txt`). The response quirks are kept (non-admin scope filter after the global top 25; empty
  `projectName` on the Admin path).
- Unloaded (`D3/check-before.md`, `D3/check-after.md`, 20 requests per role): 143–147 → 2–4 ms median.
- At 50 VUs (`../raw/load/D3-bench50-{1,2}`, `D3/PER-ROLE.md`): all calls p95 23 ms (baseline 24–26);
  `recent-history` 2–9 ms; Admin 87–90 ms (103–119); SM 27 ms (29–31).
- Load curve (`../raw/load/D3-stepped-extended`): 400 VUs p95 146 → 73 ms; 600 VUs p95 1,209 → 976 ms, errors 20 → 0,
  req/s 713 → 832. The baseline curve was unseeded (k6 v2), so only large effects are claimed.
- Migration `20261108090934_ProjectHistoriesCreatedAtIndex`: `CreateIndex` up, `DropIndex` down. Old code runs
  unchanged on the new schema and new code on the old (no query change); rollback = drop the index.
