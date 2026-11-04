# SIGAO performance engagement — final report

**Status (2026-10-31):** Phases 0–8 done, plus ADR 0002 step 3, which was built after the first version of this report found the Admin detail page over budget.

**Headline:**
- **Every LCP, INP and journey budget is met** with `PER_VIEW_DATA` on, including Admin:
  - Admin `/daos`: 8.7 s → 0.41 s;
  - Admin login → dashboard: 5.5 s → 1.1 s;
  - Admin opening a DAO: 4.3 s → 0.27 s LCP (found in Phase 7, fixed by step 3).
- **API p95 at 50 VUs, all calls:** 403 → **33 ms**.
- **Still over:** the per-endpoint reading of the API budget, for one call. `GET /projects` (the full list the role dashboards still load) is at ~270–350 ms. ADR 0002 step 4 removes it; it has not been started (§1, §7).
- **Delivery state:**
  - Everything is on branch `perf/optimization` in both repositories; nothing is pushed or deployed.
  - The per-view-data work (ADR 0002 steps 1–3) was behind `PER_VIEW_DATA`, **off by default**; the results below are with it on.
  - **Update 2026-11-04:** step 4 was added and the flag and old paths were removed (`migration/CLEANUP.md`), on branch `perf/adr-0002-step4`. The per-view paths are now the only ones.

**Where things are:**
- targets: `PHASE0.md`
- raw material: `raw/README.md`
- diagnosis: `diagnosis/DIAGNOSIS.md`, `diagnosis/REDIAGNOSIS.md`
- local fixes: `fixes/LOG.md`
- ADRs: `adr/`
- API contract: `contract/README.md`
- migration steps and canary plan: `migration/STEP1.md`, `migration/STEP2.md`, `migration/STEP3.md`
- cleanup plan: `migration/CLEANUP.md`
- fitness functions: section 5 below

**Setup for every number here** (`raw/README.md`):
- Data: `SIGAO_DB_PERF` with 5,000 projects and 400 users (`datagen/`).
- One Windows machine runs the Release API on .NET 10 (rolled forward from net9.0), SQL Server 2025 Express (≤ 4 cores, ~1.4 GB buffer pool), `next build && next start`, and the load generator.
- Production is also one server with SQL Express (Phase 0 addendum), so contention is realistic. Hardware differs, so absolute numbers will too.
- **Journeys:** median / p95 over 5 runs.
- **Load:** seeded k6 page mix.
- A change counts only if the run ranges don't overlap.

## 1. Result against the budgets

| Budget (Phase 0) | Baseline | Final, `PER_VIEW_DATA` on | Status |
|---|---|---|---|
| LCP ≤ 2.5 s, every journey and role | worst: Admin `/daos` **8,736 / 9,048 ms** | worst: J1 login page (Admin) 400 / 544 ms; Admin `/daos` 412 / 476 ms | ✅ |
| LCP ≤ 2.5 s, **Admin opening a DAO detail page** (found in Phase 7; J3 now includes Admin) | 4,292 / 4,848 ms (flag off, same build) · Lighthouse 5.5–6.7 s | **272 / 396 ms** · Lighthouse 541–596 ms | ✅ (step 3) |
| INP ≤ 200 ms | worst: Admin `/daos` **560 / 624 ms** | worst: Admin `/daos` 120 / 120 ms | ✅ |
| J1 login → dashboard ≤ 2.5 s | Admin **5,534 / 5,683 ms** | Admin 1,136 / 1,608 ms | ✅ |
| API p95 ≤ 300 ms at 50 VUs, **all calls** | **403 ms** (stepped) · 371 ms (bench, 3 runs 354–389) | **33 ms** (stepped) · 28–31 ms (bench, 2 runs) · 25 ms (CI budget run) | ✅ |
| API p95 ≤ 300 ms at 50 VUs, **per endpoint** on the critical path | 4 of 13 endpoints over (`projects` 745, `my-notifications` 687, `summary` 655, `recent-history` 465 ms) | all ≤ 300 ms **except `GET /projects`: 268–353 ms** (4 runs with the step 3 mix); Admin-only `recent-history` 195–333 ms, over 300 in 2 of 7 runs (≤ 14 samples each) | ⚠️ **open** (§7) |

**What's still over: `GET /projects`, now only on the role dashboards.**
- **What it returns:** the user's whole project aggregate. 9.8–16 MB for the reviewer roles; 121 MB for Admin, who no longer calls it on any measured page.
- **Who still calls it:**
  - the role dashboards (SM, ST, CE, SB, SOR, TP);
  - `login()` for those roles;
  - `/reports` and `/projects-cadres/[id]`. These genuinely analyse every project, so the ADR keeps the list there.
- **What it costs:** the journeys stay within budget (SM/ST dashboards settle in 0.6–0.75 s). Only the per-endpoint API budget misses, by ~0–60 ms.
- **The fix:** ADR 0002 **step 4**, per-view data for the role dashboards. It's not started.
- **Until then:** the k6 ratchet (≤ 400 ms) stops it getting worse.
- **The other endpoint:** `recent-history` is borderline, and only the Admin VU calls it. It holds the same 400 ms ratchet; it is the non-admin "0 items" query (§7).
- **Decision for you:** do step 4, or accept the per-endpoint miss.

## 2. Journeys: baseline → final

Median / p95 in ms, 5 runs.
- **Baseline:** Phase 1, `raw/journeys/baseline`.
- **After local fixes:** Phase 3, `diagnosis/journeys-baseline-vs-phase3.md`.
- **Final, flag off and flag on:** measured on one build in the same session.
  - J1, J2: step 2 (`migration/step2-journeys-off-vs-on.md`; SM/ST J1 re-run flag-on-first, `step2-j1-order-check.md`).
  - J3: step 3 (`migration/step3-journeys-off-vs-on.md`, with a second flag-on run measured after flag off in `step3-journeys-off-vs-on-second.md`).
  - J4: step 1 (`migration/step1-journeys-off-vs-on.md`); steps 2–3 don't touch it.

| Journey | Role | Metric | Baseline | After local fixes | Final, flag off | **Final, flag on** | Budget |
|---|---|---|---:|---:|---:|---:|---|
| J1 login → dashboard | Admin | submit → settled | 5,534 / 5,683 | 4,835 / 5,345 | 4,467 / 4,786 | **1,136 / 1,608** | 2,500 ✅ |
| | SM | submit → settled | 918 / 1,006 | 757 / 779 | 725 / 843 | **744 / 817** | ✅ |
| | ST | submit → settled | 741 / 810 | 626 / 644 | 598 / 610 | **607 / 634** | ✅ |
| | all | LCP (login page) / INP | ~400 / 16–24 | ≈ | ≈ | ≈ | ✅ |
| J2 `/daos` | Admin | LCP | 8,736 / 9,048 | 6,828 / 8,676 | 6,100 / 6,380 | **412 / 476** | 2,500 ✅ |
| | Admin | INP | 560 / 624 | 552 / 744 | 472 / 552 | **120 / 120** | 200 ✅ |
| | Admin | type → results shown | 1,701 / 1,808 | 1,555 / 1,948 | 1,446 / 1,567 | **665 / 676** | — |
| | SM | LCP / INP | 1,180 / 1,356 · 56 / 72 | 752 / 844 · 32 / 40 | 696 / 748 · 24 / 32 | **312 / 368 · 32 / 48** | ✅ |
| | ST | LCP / INP | 780 / 856 · 40 / 64 | 564 / 568 · 40 / 56 | 504 / 564 · 32 / 56 | **268 / 304 · 40 / 56** | ✅ |
| | SM / ST | type → results shown | 535 / 464 | 445 / 413 | 437 / 428 | **660 / 628** (worse: 300 ms debounce) | — (INP unchanged) |
| J3 detail → transmit | **Admin** (load only) | load detail | not measured | not measured | 4,558 / 5,110 | **550 / 673** | — |
| | **Admin** | LCP | not measured | not measured | 4,292 / 4,848 | **272 / 396** | 2,500 ✅ (was ❌) |
| | SM | load detail | 986 / 1,052 | 775 / 843 | 774 / 822 | **537 / 590** | — |
| | SM | LCP / INP | 716 / 796 · 24 / 32 | 516 / 584 · 24 / 32 | 508 / 564 · 24 / 40 | **256 / 312 · 24 / 32** | ✅ |
| | SM | consult 3 docs · transmit | 2,955 · 719 | 2,946 · 676 | 2,974 · 688 | **2,969 · 337** | — |
| J4 upload | ST | load detail · upload | 795 · 146 | 693 · 147 | 711 · 156 | **735 · 145** | — |
| | ST | LCP / INP | 488 / 572 · 48 / 56 | 388 / 404 · 32 / 56 | 416 / 472 · 48 / 56 | **408 / 444 · 32 / 56** | ✅ |

**Reading the table:**
- **Baseline and Phase 3 were measured on other days and builds than the final pair.** Compare the two "final" columns with each other (same build, same session); compare the earlier columns only for large effects.
  - **Example:** J3 SM detail is 775 ms after Phase 3, 833 ms on the step 1 build and 774 ms on the step 3 build, all flag off. Those gaps are between sessions, not regressions.
- **The only slower result is on purpose.** On the new `/daos`, search results show ~200 ms later for SM and ST because of the 300 ms debounce. INP, the budget metric, is unchanged.
- **Comparing paths needs alternating order.** The first step 2 run showed SM/ST login 160–256 ms slower with the flag on. It came only from running second against a warmed API, and disappeared with the order reversed.

**Lighthouse (Phase 7 check) agrees** (median of 3, desktop, no throttling):

| Page | Flag on, before step 3 (2 runs) | **Flag on, step 3** | Flag off |
|---|---:|---:|---:|
| `/login` | 448 · 459 ms | **443 ms** | 445 ms |
| Admin `/daos` | 603 · 568 ms | **567 ms** | **7,318 ms** |
| SM `/daos` | 473 · 636 ms | **480 ms** | 929 ms |
| Admin `/dashboard` | 608 · 687 ms | **624 ms** | **4,408 ms** |
| SM `/dashboard` | 564 · 595 ms | **556 ms** | 1,296 ms |
| SM `/dao/[id]` | 844 · 959 ms | **414 ms** | (= before step 3) |
| **Admin `/dao/[id]`** | **5,542 · 6,152 ms** | **596 ms** | (= before step 3) |

- **Sources:** `raw/fitness/lighthouse-flag-on.md` (before step 3, run 2), `raw/fitness/lighthouse-step3.md` (step 3, fresh DB) and `raw/fitness/lighthouse-flag-off.md`.
- **Outlier:** one SM detail run took 7,691 ms before step 3 (the other five: 809–1,894 ms). Not investigated; the median is what's budgeted.
- **Admin `/dashboard` LCP depends on the data, not only the code.** On a DB where the J3 runs had just added history entries, it measured 942–996 ms. The LCP element was then a new recent-activity line instead of the heading; the network timings were the same. On a fresh DB it's 624 ms.

## 3. Local fixes (Phase 3, `fixes/LOG.md`)

Gate for every fix:
- 152/152 identical API responses;
- p95 at 50 VUs outside the HEAD noise band (354–389 ms) in both runs;
- the test gate.

| Fix | What | p95 @ 50 VUs (2 runs) | Verdict |
|---|---|---|---|
| — | HEAD reference | 371 (354, 371, 389) | — |
| **L3** | narrow root projects query, references loaded by their own queries; memory grant **605 → 3 MB** | **282** (289, 275) | kept (+ refinement 37ea44e: track exactly what the Includes tracked) |
| **L1** | id-only access checks for `my-notifications` and non-admin `recent-history` | **167** (163, 170) | kept |
| **L2** | `/projects/summary` from one projection query; Admin summary 1.74–1.94 s → 0.10–0.15 s | **120** (120, 120) | kept |
| L5 | compact JSON: −30 % bytes | 130 (130, 131) | **reverted**: no gain beyond noise at the API or in the browser |
| **L8** | `/daos` table follows the filters through `useDeferredValue` | SM INP 80 → **32** ms, ST 56 → 48 ms, Admin ≈ | kept (Admin needed ADR 0002) |
| unread | `my-notifications/unread` returns `NotificationDto`s (approved contract change) | busiest SM **585 MB / 821 ms → 36.6 KB / 146 ms** | kept |
| L4, L6, L7 | no-tracking reads, indexes, `password-status` dedupe | — | not applied: no budget needed them; L4 carries a tracking fix-up risk |

## 4. Architectural changes

### ADR 0002: per-view data (`adr/0002-per-view-data.md`)

**Status:**
- **Accepted:** steps 1–3 built behind `PER_VIEW_DATA`.
- **Step 3:** built after this report's first version found the Admin detail page over budget (`migration/STEP3.md`).
- **Not started:** step 4 (role dashboards).

**Predicted vs measured** (predictions written in the ADR or the step notes before measuring):

| Step | Metric | Predicted | Measured | |
|---|---|---|---|---|
| 1 `/daos` paged on the server | Admin `/daos` LCP | 550–900 ms | **440 / 464 ms** | better (the anchor included the ST's own project list, which step 1 also removed) |
| | Admin `/daos` INP | 30–60 ms | **120 / 136 ms** | within budget, above prediction: the pager re-render and the Radix select now set the slowest interaction |
| | API CPU @ 50 VUs | −25 to −35 % | **−30 %** (3.5 → 2.45 cores) | ✅ |
| | API p95 @ 50 VUs | 90–110 ms | **68 / 65 ms** | better |
| 2 Admin dashboard widget input | J1 Admin | 0.9–1.2 s | **1,136 / 1,608 ms** | ✅ |
| | API CPU @ 50 VUs | −5 to −15 % | **−14 %** (2.45 → 2.10 cores) | ✅ |
| | API p95 @ 50 VUs | ≈ | 62 / 59 ms | ≈ (3–6 ms lower) |
| 3 detail by id | J3 SM load detail | ≈ 500–650 ms (ADR) | **537 / 590 ms** | ✅ |
| | J3 Admin LCP, API CPU | not predicted (Admin wasn't in J3; no CPU prediction written before measuring) | LCP **272 / 396 ms**; CPU **−48 %** (2.17 → 1.14 cores, step 2 vs step 3 mix, alternating runs) | measured only |

**Equivalence evidence:**
- **Old paths:**
  - 152/152 contract responses, at every commit and again in the Phase 7 check (`raw/contract-ci/contract.txt`);
  - the `/daos` and `withAuth` characterization tests (16) and the pending-actions widget characterization tests (15 fixture projects, mutation-checked), unchanged since Phase 5.
- **New paths:**
  - paged summary vs the client rules: 339 filter combinations × 8 users, 61,620 rows, 1,469 pages, Export and past-end pages, **0 differences** (`migration/step1-summary-comparison.md`; re-run in Phase 7: `raw/contract-ci/summary-paged.md`);
  - pending-action-projects vs `/projects` filtered and projected: identical for all 8 users (`migration/step2-pending-actions-comparison.md`, `raw/contract-ci/pending-actions.md`);
  - the same widget fixtures through the new input;
  - browser: the same 1,152 Admin actions in the same order, off → on → off;
  - **step 3:** `/projects/{id}/full` vs the `/projects` element for **every project in 8 users' lists**, 7,850/7,850 identical, out-of-scope → 403, unknown → 404 (`migration/step3-project-full-comparison.md`). Plus 12 characterization tests (written first, mutation-checked) and 15 flag-on tests of the detail page, and 6 SM transmits on the real views landing in the DB.
- **Intended differences:**
  - projects without a project master show on the new `/daos` instead of putting the page in its error state;
  - an out-of-scope detail id shows "Accès refusé" (403) instead of "non trouvé".

**Rollback:**
- **How:** turn the flag off. There's no schema or data change.
- **Rehearsed** in the browser for every step: `migration/step1-rollback-browser.md`, `step2-rollback-browser.md`. For step 3, the flag-off J3 runs on the same build used the full list again in every repetition.
- The canary plan and its automatic-rollback thresholds are in `migration/STEP1.md`.

**Load curve before / after** (stepped 1 → 100 VUs, p95 ms · req/s; files: `raw/load/baseline`, `raw/load/after-phase3`, `raw/load/final-per-view` (steps 1–2), `raw/load/final-step3`):

| VUs | Baseline | After local fixes | Steps 1–2 | **Steps 1–3 (final)** |
|---:|---|---|---|---|
| 1 | 90 · 2.9 | 59 · 3.2 | 44 · 3.5 | **18 · 3.4** |
| 5 | 90 · 13.0 | 87 · 13.3 | 43 · 13.9 | **20 · 13.3** |
| 10 | 118 · 27.7 | 92 · 27.0 | 43 · 28.4 | **16 · 28.3** |
| 20 | 174 · 52.0 | 89 · 55.5 | 47 · 57.9 | **26 · 55.7** |
| 35 | 241 · 90.9 | 112 · 96.6 | 64 · 98.9 | **32 · 100.2** |
| **50** | **403 · 123.0** | 120 · 141.8 | 73 · 147.6 | **33 · 148.9** |
| 75 | 1,595 · 103.4 | 151 · 197.4 | 76 · 217.5 | **40 · 216.5** |
| 100 | 2,312 · 119.7 | 261 · 260.3 | 141 · 280.4 | **43 · 299.5** |

**Resources at 50 / 100 VUs:**

| | Baseline | After local fixes | Steps 1–2 | **Final** |
|---|---|---|---|---|
| API CPU (cores) | 4.9 / 5.5 | 3.2 / 6.1 | 2.1 / 4.5 | **1.1 / 2.4** |
| SQL CPU (cores) | 3.0 / 3.3 | 1.3 / 3.0 | 1.1 / 2.5 | **0.7 / 1.7** |
| Machine CPU | 82 / 91 % | 60 / 94 % | 49 / 81 % | **37 / 56 %** |
| GC pause | 19 / 22 % | 11 / 21 % | 8 / 15 % | **4 / 8 %** |

Errors: 0 at every step, in every run.

**Knee:**
- **Baseline:** 35 VUs, and throughput *fell* after 50 VUs.
- **Final:** throughput grows in proportion to load all the way to 100 VUs (+45 % from 50 to 75, +38 % from 75 to 100), and p95 stays ≤ 43 ms. `summarize_k6.py` reports a "knee at 75 VUs" only because of its 2× rule against a 1-VU p95 of 18 ms.
- **Capacity on this box:** ≈ 2.4× the baseline's peak throughput, with the machine at 56 % CPU at 100 VUs. The knee is well beyond the 2× target load.

**Run conditions:**
- One run each, seeded (`randomSeed`); the baseline stepped run was unseeded (`raw/README.md`). The step differences are far beyond the unseeded spread (365–672 ms at 50 VUs).
- The steps 1–2 run was against the parent session's long-running API. The final run was against a freshly started API on a freshly rebuilt DB.

**Per endpoint at 50 VUs (final stepped run):**
- `projects` p95 is **327 ms**; `project-full` is 10 ms.
- **Admin-only calls look slow here, on few samples:** `recent-history` 333, `pending-action-projects` 79 ms. They come from the single Admin VU, so there are **4 samples** per 75 s plateau and "p95" is the slowest single call. The 165 s bench runs (12–14 samples) gave 195–316 and 75–134 ms.
- **`projects` p95 per role, before step 3** (step 2 bench runs):

  | Role | p95 |
  |---|---|
  | **Admin** | **2.7–3.1 s** (121 MB, only on its detail-page views; gone with step 3) |
  | SOR | ~535–550 ms |
  | TP | ~420–435 ms |
  | ST | 264–333 ms |
  | SB | 242–302 ms |
  | SM, CE | 191–264 ms |

### ADR 0003: read path through Server Actions (`adr/0003-read-path.md`)

**Recommendation:** keep Server Actions, and re-decide after ADR 0002 step 1 if Admin `/daos` or J1 Admin p95 exceeds 2.0 s.
- **Measured p95:** 476 ms and 1,608 ms. **Trigger not hit; nothing was changed.**
- **Second trigger not re-measured:** whether the hop takes > 30 % of a journey's critical path was not measured after step 2. With the large payloads gone, it is no longer the dominant cost (`REDIAGNOSIS.md`).
- **Status:** proposed, recommendation "keep". There's no code and no rollback to manage.

## 5. Fitness functions (Phase 7)

All runnable locally. Output from this session is in `raw/fitness/`, `raw/load/ci-budget-*` and `raw/contract-ci/`. Each check was shown to **fail** on a deliberate violation before being trusted.

| Check | Where | Enforces | Passing run | Shown failing on |
|---|---|---|---|---|
| Lighthouse LCP budget | `SIGAO-3/scripts/perf/lighthouse-budgets.mjs`, `budgets.json` (`npm run check:lighthouse`) | median LCP ≤ 2.5 s on `/login`, `/daos`, `/dashboard` and `/dao/[id]` (Admin, busiest SM). The Admin detail page's temporary ratchet was removed with step 3 | 7 pages 414–624 ms (step 3, fresh DB) | flag off: Admin `/daos` 7,318, Admin `/dashboard` 4,408 ms, exit 1 |
| Bundle budget | `SIGAO-3/scripts/perf/check-bundle-budgets.mjs` (`npm run check:bundle`) | First Load JS per route ≤ end-of-engagement size + 5 % (e.g. `/daos` 213 kB, `/dao/new` 231 kB); every page must have a budget | 21 routes within budget (104.6–219.6 kB) | (budget arithmetic; a page without a budget fails) |
| Import cycles | `SIGAO-3/.dependency-cruiser.cjs` + `.dependency-cruiser-known-violations.json` (`npm run check:deps`) | no cycles beyond the 27 known (all via `lib/types.ts`) | 0 new, 27 known | — (dependency-cruiser's baseline mechanism) |
| No new readers of the global project list | same config, rule `no-new-project-list-readers` | only today's legacy modules may import `stores/project-store` | 0 violations | a new page importing the store: exit 1 |
| Migrated paths stay migrated | `SIGAO-3/src/test/architecture/per-view-data.arch.test.ts` (part of Vitest) | `ServerPagedDaosPage` uses no project store; the pending-actions widget reads `projects` only through its seam; the Admin `Dashboard` and `PerViewDaoDetailsPage` never read `projects` | 8/8 (4 rules + 4 detector checks) | a store read injected into `ServerPagedDaosPage` and into `Dashboard`: 2 failures |
| API layers | `perf/scripts/check_api_layers.py` | controllers never reference `AppDbContext` or the repositories; no new Services → Data or Repositories → DTOs references (ratchet) | 194 files, 0 violations | a controller referencing `AppDbContext`: exit 1 |
| API latency budget | `perf/ci/api-budget.sh` (k6 thresholds in `load/k6-stepped.js`, `BUDGET=1`) | 50 VUs: p95 ≤ 300 ms overall and per endpoint, 0 failed requests; `projects` and the Admin-only `recent-history` on a ratchet ≤ 400 ms | step 3: 25 ms overall, `project-full` 7, `projects` 268 ms | flag off: `projects` 440 ms, k6 exit 99 |
| API contract and equivalence | `perf/ci/contract-check.sh` | 152 responses = reference; paged summary = `/daos` rules; pending actions = `/projects` projection (the step 3 harness, `scripts/compare_project_full.py`, takes ~5 min and is run per change, not in the nightly script) | 152/152, 0 differences, identical (also on the step 3 API) | one reference hash altered: 151/152, exit 1 |

**Proposed CI** (no pipeline exists yet; the merge history is Azure DevOps, so both files are Azure Pipelines YAML):
- **`SIGAO-3/azure-pipelines.yml`:** every PR, hosted agent. Vitest (with the architecture test), dependency rules, `next build` with the flag on, bundle budget.
- **`SIGAO-API/azure-pipelines.yml`:**
  - **Checks**, every PR: API build, layer rules.
  - **Perf**, nightly and on demand: on a self-hosted Windows agent with SQL Express like production. It rebuilds the perf DB, starts the Release API and the web production build, then runs contract → API budget → Lighthouse.
  - **Prerequisites:** an agent pool `SIGAO-Perf` and a secret variable group `sigao-perf` (`PERF_PASSWORD`). If the repositories live on GitHub rather than Azure Repos, the `resources.repositories` entry needs `type: github`.
- **Not validated:** neither file has been run by Azure DevOps.

**Caveats:**
- **Lighthouse can't measure INP,** which needs real interactions. INP stays measured by `scripts/journeys.mjs`, which isn't wired into CI.
- **Bundle budgets are a ratchet, not a target.** Bundle size was never a problem (`raw/README.md` §6).
- **Most Phase 7 runs used the parent session's long-running Release API, not a freshly started one.** This session couldn't restart it. The API has no caches, so the contract results don't depend on it; those latency numbers are on a warm API. The step 3 measurements used a freshly started API on port 5011.
- **`monitor.sh` now samples the API process listening on `API_PORT`.** Before, with two `sigao.api` processes running, it would have sampled whichever started first.

## 6. Expected real-user and canary metrics

From `migration/STEP1.md` / `STEP2.md`, for the canary cohort vs control. Absolute values will differ with production hardware:
- **Admin `/daos`:**
  - LCP from several seconds to under ~0.5–0.6 s, an order of magnitude;
  - INP from ~0.5–0.7 s to ~0.1–0.15 s.
- **SM/ST `/daos` LCP:** −40 to −60 %. Search results show ~0.2 s later (the debounce); INP unchanged.
- **Admin login → dashboard:** ~4.5 s → ~1.1–1.6 s.
- **API CPU** at the same traffic: ≈ −67 % against Phase 3 (3.5 → 1.14 cores) (step 1 −30 %, step 2 a further −14 %, step 3 a further −48 %).
- **`/projects` calls per session:** fewer for Admin and Consultant, and for anyone who lands on `/daos`.
- **SQL `RESOURCE_SEMAPHORE` waits:** should stay near zero. They went away with L3.
- **Detail page (step 3):** Admin LCP from ~4–6 s to ~0.3–0.6 s; SM/ST detail −30 to −50 %; a save-and-refresh (e.g. transmit to CE) ~0.3 s faster. Out-of-scope links now show "Accès refusé": watch its rate in the canary.
- **No change for J4** (upload) or the role dashboards until step 4.
- **Automatic rollback thresholds:** `STEP1.md`. They need RUM (`web-vitals` → an API endpoint, tagged with role and cohort) and a per-user flag cookie. Neither is built yet; both are prerequisites of the canary.

## 7. Remaining risks and open items

| Risk / item | Impact | Status / next step |
|---|---|---|
| **`GET /projects` p95 268–353 ms at 50 VUs** (per-endpoint budget 300); per role SOR ~540 and TP ~430 ms before step 3 | the role dashboards and non-Admin login wait on the full aggregate (journeys still within budget); it grows linearly with data | **open.** ADR 0002 step 4 removes it from the dashboards; k6 ratchet ≤ 400 ms until then. Your call |
| **S1: Server Actions are queued** one at a time per client, and each response is parsed and re-encoded as RSC on the shared server | small now (small payloads), but every new sequential read adds a round trip; Node CPU competes with the API and SQL on one box | ADR 0003 "keep"; re-open if J1 or `/daos` p95 passes 2.0 s, or if a page needs many parallel reads |
| **Single server with SQL Server Express** (S4) | API, Next.js and SQL share ≤ 4 SQL cores and a ~1.4 GB buffer pool; after Phase 3 the CPU knee is beyond 100 VUs, but data growth is linear (history, notifications) | the nightly Perf stage is the early warning. L6's indexes are the first lever if `my-notifications` grows; Express's caps are a cost decision outside this engagement |
| **Latent `projectMasterId: null` bug on the old `/daos` path** | one project without a master puts the whole old page into its error state | kept on purpose (old path pinned); disappears when the old path is deleted (`migration/CLEANUP.md`) |
| **Non-admin `recent-history` returns 0 items** for most users with the default `limit=5` | the dashboard's recent-activity widget is empty for most non-admins: it takes the 25 newest entries system-wide, then filters to the user's scope | existing behaviour, observed in Phase 3 and not changed (equivalence). A functional fix (filter, then take) changes the response and needs its own approval. `recent-history` is also the next-slowest endpoint: 195–333 ms over 7 runs, over 300 ms in 2 (single Admin VU, ≤ 14 samples); k6 ratchet ≤ 400 ms |
| **Unmerged e2e fix** `test/full-journey-sb-estimation` (SIGAO-3) | `full-journey` fails at "SM signs the DAO" on every commit (the spec predates `VALIDATION_ESTIMATION_SB`), so that journey isn't guarded | merge after review; until then the gate is "5 pass, full-journey fails at that step and nowhere earlier" |
| Canary prerequisites not built | the flag is build-time plus a per-browser override; RUM doesn't exist | per-user flag cookie and `web-vitals` reporting before stage 1 (`STEP1.md`) |
| Measurement environment | .NET 10 roll-forward vs net9.0 in production; k6 on the same box | before/after comparisons are valid; absolute numbers indicative |

## 8. Cleanup plan

`migration/CLEANUP.md`:
1. Run the canary to 100 % (`STEP1.md`).
2. Hold for **20 working days** with every rollback threshold green and the nightly Perf stage green.
3. Delete the old paths, step 1 first, one PR per step.
4. Delete the flag.
5. In the same PRs, tighten the fitness functions: remove the migrated modules from the dependency-cruiser allow-list, and lower the `projects` ratchet once step 4 lands.

`GET /projects` itself stays for `/reports` and `/projects-cadres/[id]`; it leaves the role dashboards with step 4.
