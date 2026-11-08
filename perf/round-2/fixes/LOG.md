# Round 2 — Phase 3: local fixes, one per commit

Gate for every fix: the test suites pass (web vitest, API xunit), characterization tests unchanged, and the gain
exceeds run-to-run noise (ranges don't overlap) in alternating runs on fresh data. Diagnosis: `../diagnosis/DIAGNOSIS.md`.

| Fix | Commit | What | Before | After | Verdict |
|---|---|---|---|---|---|
| D1 step 1 | SIGAO-3 `85c78ba` (tests `c780a60`) | `/daos` project filter memoised, options mounted only while open | Admin stage-filter step 574 / 733, 525 / 607 ms; long tasks 1.5–1.7 s / run | 368 / 372, 351 / 395 ms; long tasks 0.4 s | **kept** |
| D1 step 2 | SIGAO-3 `754e3b3` | options mounted in batches of 200 per frame after opening | Admin INP 416 / 432, 408 / 448 ms (opening the project filter) | **40 / 56, 40 / 56 ms**; long tasks 0.4 → 0.5–0.7 s (batches while the list fills) | **kept** |
| D3 | SIGAO-API (this commit) | index `IX_ProjectHistories_CreatedAt` (additive migration, no query change) | `recent-history` 143–147 ms unloaded; grant 873 MB; 10,859 reads; p95 at 50 VUs 167–229 | **2–4 ms**; grant 0; 188 reads; p95 2–9 ms; 152 / 152 responses identical | **kept** |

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
