# ADR 0002, step 1: `/daos` filtered and paged on the server (`PER_VIEW_DATA`)

**Status:** built and verified locally; **not deployed.** The flag is off by default.

## What changed

**API** (SIGAO-API b0ea782):
- `GET /projects/summary` with query parameters → `{ items, total }`, filtered with the `/daos` rules. Without parameters: unchanged.
- `GET /projects/summary/facets` → the values present in the user's scope, for the dropdowns.

**Web** (SIGAO-3, this step's commit):
- **`/daos` with `PER_VIEW_DATA` on:** one page of 50 rows from the server, search debounced by 300 ms, a pager, facets for the dropdowns, and Export fetching every matching row. A project without a project master is shown normally instead of turning the page into its error state (decision of 2026-10-30).
- **Hard page loads (`restoreSession`) with the flag on** no longer load the full project list at start-up. Pages that read it (dashboard, `/dao/new`, `/projects-cadres/[id]`, `/reports`) load it themselves (`useProjectsDataset`); `/dao/[id]` already did.
- **`login()` still loads the list:** the dashboard it lands on reads it until steps 2 and 4. Loading it after the dashboard mounted made SM/ST login 0.3–0.55 s slower in the first measurement, so that was changed.
- **With the flag off,** every path is the old code.

## Equivalence evidence

| Check | Result |
|---|---|
| Old path, API: 152 contract responses (`perf/contract`) | 152/152 identical |
| Old path, web: `/daos` and `withAuth` characterization tests (unchanged since Phase 5) | 16/16 pass |
| New path vs old rules: comparison harness (`step1-summary-comparison.md`) | 339 filter combinations × 8 users, 61,620 rows, 1,469 pages, Export and past-end pages: **0 differences** |
| New path, web: server-paged `/daos` tests, flag-on start-up tests | 8 + 7 pass. They caught one bug before release: a search change fetched the old page number first |
| All Vitest | 76/76 |
| Playwright e2e (flag off) | 5 pass; `full-journey` fails at the known stale step (fixed on branch `test/full-journey-sb-estimation`, not merged) |
| J3, J4 with the flag on (detail page, upload) | work; ≈ flag off |

**One intended difference:** projects without a project master show on the new path.

## Measured vs predicted

**Browser** (`step1-journeys-off-vs-on.md`; one build, same API and DB, 5 runs each, median / p95):

| Journey | Flag off | Flag on | Budget |
|---|---|---|---|
| Admin `/daos` LCP | 6,832 / 7,416 ms | **440 / 464 ms** | ✅ 2,500 (was ❌) |
| Admin `/daos` INP | 672 / 728 ms | **120 / 136 ms** | ✅ 200 (was ❌) |
| SM `/daos` LCP | 820 / 844 ms | 304 / 316 ms | ✅ |
| ST `/daos` LCP | 576 / 644 ms | 244 / 280 ms | ✅ |
| Time until search results show (SM / ST) | ~440 ms | ~640 ms | not a budget metric: the 300 ms debounce. INP unchanged |
| J1 login → dashboard (all roles) | Admin 4,955 · SM 742 · ST 634 ms | ≈ (within noise) | Admin ❌ 2,500, step 2 |

**ADR prediction for Admin `/daos`:** LCP 550–900 ms, INP 30–60 ms.
- **LCP: measured 440 ms**, below the predicted range. The anchor (the ST's 564 ms) included the ST's own project list in its start-up, which step 1 also removes.
- **INP: measured 120 ms.** Within budget, but above the prediction: the pager re-render and the Radix select, not the table, now set the slowest interaction.

**API under load** (bench, 50 VUs, 2 runs each):

| | p95 | API CPU | req/s |
|---|---|---|---|
| Flag off (L2 runs) | 120 / 120 ms | ~3.5 cores | 147 |
| Flag on | **68 / 65 ms** | **2.45 cores (−30 %)** | 152 |

**Prediction written before measuring:** CPU −25 to −35 % (✅ measured −30 %), p95 90–110 ms (measured 65–68 ms, better). Removing the largest calls also shortens the queues behind them, so the tail improves more than in proportion.

## Rollback

Rehearsed (`step1-rollback-browser.md`): on one build, switching the flag off brings back the old page exactly (Admin 5,003 rows, no pager; SM 429), and the API's old call is unchanged. **To roll back:** turn the flag off. No data or schema change is involved.

> **Superseded (2026-11-04):** the old paths and `PER_VIEW_DATA` were removed before any canary (`CLEANUP.md`). Rolling back now means reverting that change.

## Canary plan (prepared, not executed)

**Prerequisite.** The flag is build-time (`NEXT_PUBLIC_PER_VIEW_DATA`), plus a per-browser override (`window.__SIGAO_FLAGS__`). A percentage canary needs a per-user switch:
- a small change: resolve `PER_VIEW_DATA` from a cookie that the login response or Next middleware sets from a stable hash of the user id;
- the cookie is read before `isFlagOn` falls back to the build flag.

Production is one server, so control and canary share the same API and database. Compare them by cohort, not by host.

| Stage | Cohort | Minimum duration | Advance when |
|---|---|---|---|
| 0 | the team (manual override) | 2 working days | no functional issue reported |
| 1 | 10 % of users, at least 1 Admin and 2 SMs | 3 working days | all thresholds green |
| 2 | 50 % | 3 working days | all thresholds green |
| 3 | 100 %; the build flag on by default | — | then start ADR 0002 step 2 |

**Compared, canary vs control** (needs RUM: e.g. `web-vitals` posting LCP/INP with route, role and cohort to an API endpoint, plus API logs tagged with the cohort):
- `/daos` LCP and INP, p75 and p95, per role;
- the `/daos` error-state rate;
- Export success;
- `/projects/summary` 5xx rate and p95;
- server CPU;
- SQL `RESOURCE_SEMAPHORE` wait time;
- number of `/projects` calls per session (expected to drop for users who open `/daos` directly).

**Automatic rollback** (switch the cohort to off) if, sustained over 30 minutes with at least 50 page views in the canary:
- canary `/daos` p75 LCP > 2,500 ms, or INP p75 > 200 ms;
- canary `/daos` error-state rate > control + 1 percentage point;
- `/projects/summary` (paged) 5xx rate > 0.5 %;
- server CPU > 85 % for 10 minutes while the canary share grew (the shared server).

**Expected in real-user metrics after full rollout** (from the local measurements; absolute values will differ with hardware):
- Admin `/daos` LCP drops by roughly an order of magnitude (seconds → under 0.5 s);
- SM/ST `/daos` LCP drops ~40–60 %;
- `/daos` INP for Admin goes from ~0.5–0.7 s to ~0.1–0.15 s;
- API CPU drops ~30 % at the same traffic, with `/projects` calls per session down for users who land on `/daos`.
