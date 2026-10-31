# SIGAO performance engagement — final report

**Status (2026-10-31):** Phases 0–8 done.

**Headline:**
- **Every journey budget defined in Phase 0 is met** with `PER_VIEW_DATA` on:
  - Admin `/daos`: 8.7 s → 0.41 s;
  - Admin login → dashboard: 5.5 s → 1.1 s;
  - API p95 at 50 VUs: 403 → 73 ms.
- **Two misses remain**, both from the same full project list:
  - Admin opening a DAO detail page: **5.5–6.7 s**, found in Phase 7;
  - `GET /projects`: per-endpoint p95 ~350–400 ms.
- ADR 0002 step 3 fixes them (§1, §7). Everything is on branch `perf/optimization` in both repositories; nothing is pushed or deployed. The per-view-data work (ADR 0002 steps 1–2) is behind `PER_VIEW_DATA`, which is **off by default**. The results below are with it on, as they would be after the canary.

**Where things are:**
- targets: `PHASE0.md`
- raw material: `raw/README.md`
- diagnosis: `diagnosis/DIAGNOSIS.md`, `diagnosis/REDIAGNOSIS.md`
- local fixes: `fixes/LOG.md`
- ADRs: `adr/`
- API contract: `contract/README.md`
- migration steps and canary plan: `migration/STEP1.md`, `migration/STEP2.md`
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
| LCP ≤ 2.5 s, the measured journeys (J1–J4 as defined in Phase 0: J3 for SM, J4 for ST) | worst: Admin `/daos` **8,736 / 9,048 ms** | worst: J3 SM detail 584 / 632 ms; Admin `/daos` 412 / 476 ms | ✅ |
| LCP ≤ 2.5 s, **Admin opening a DAO detail page** (found in Phase 7; never part of J3) | not measured | **5.5–6.7 s** (Lighthouse, 2 sessions, 6 runs; SM on the same page: 0.8–1.0 s) | ❌ **open** (§7) |
| INP ≤ 200 ms | worst: Admin `/daos` **560 / 624 ms** | worst: Admin `/daos` 120 / 120 ms | ✅ |
| J1 login → dashboard ≤ 2.5 s | Admin **5,534 / 5,683 ms** | Admin 1,136 / 1,608 ms | ✅ |
| API p95 ≤ 300 ms at 50 VUs, **all calls** | **403 ms** (stepped) · 371 ms (bench, 3 runs 354–389) | **73 ms** (stepped) · 60 ms (CI budget run) · 59–62 ms (bench, 2 runs) | ✅ |
| API p95 ≤ 300 ms at 50 VUs, **per endpoint** on the critical path | 4 of 13 endpoints over (`projects` 745, `my-notifications` 687, `summary` 655, `recent-history` 465 ms) | all endpoints ≤ 300 ms **except `GET /projects`: 345–382 ms** (4 runs); `recent-history` 232–295 ms is close | ⚠️ **one endpoint open** (§7) |

**What's still over: one root cause, `GET /projects`.**
- **What it returns:** the user's whole project aggregate. 121 MB for Admin, 9.8 MB for the busiest SM.
- **Who still calls it:**
  - the detail page `/dao/[id]`, for every role;
  - the role dashboards (SM, ST, CE, SB, SOR, TP);
  - `/reports` and `/projects-cadres/[id]`;
  - `login()` for those roles.
- **What it costs:**
  - **Admin opening any DAO:** a 5.5–6.7 s LCP, over budget. That's the same cost Admin `/daos` had before step 1.
  - **The API:** the per-endpoint p95 of 345–396 ms at 50 VUs.
- **Why it was missed:** Phase 0 defined J3 for the SM only, so this didn't show until the Phase 7 Lighthouse check measured the detail page for Admin.
- **The fix:** ADR 0002 **step 3** (`GET /projects/{id}/full` for the detail page). It's designed in the ADR but not built: by the default decision for this phase, steps 3–4 weren't done. Step 4 (role dashboards) removes the remaining per-endpoint cost.
- **Until then:** the CI checks hold both at today's level (Admin detail LCP ≤ 7.5 s, `projects` p95 ≤ 400 ms) so they can't get worse.
- **Decision for you:** build step 3 (and 4), or accept these two misses.

## 2. Journeys: baseline → final

Median / p95 in ms, 5 runs.
- **Baseline:** Phase 1, `raw/journeys/baseline`.
- **After local fixes:** Phase 3, `diagnosis/journeys-baseline-vs-phase3.md`.
- **Final, flag off and flag on:** measured on one build in the same session.
  - J1, J2: step 2 (`migration/step2-journeys-off-vs-on.md`; SM/ST J1 re-run flag-on-first, `step2-j1-order-check.md`).
  - J3, J4: step 1 (`migration/step1-journeys-off-vs-on.md`); step 2 doesn't touch them.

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
| J3 detail → transmit | SM | load detail | 986 / 1,052 | 775 / 843 | 833 / 894 | **884 / 919** (≈ off) | — |
| | SM | LCP / INP | 716 / 796 · 24 / 32 | 516 / 584 · 24 / 32 | 568 / 632 · 32 / 40 | **584 / 632 · 24 / 40** | ✅ |
| | SM | consult 3 docs · transmit | 2,955 · 719 | 2,946 · 676 | 2,991 · 742 | **2,998 · 665** | — |
| J4 upload | ST | load detail · upload | 795 · 146 | 693 · 147 | 711 · 156 | **735 · 145** | — |
| | ST | LCP / INP | 488 / 572 · 48 / 56 | 388 / 404 · 32 / 56 | 416 / 472 · 48 / 56 | **408 / 444 · 32 / 56** | ✅ |

**Reading the table:**
- **Baseline and Phase 3 were measured on other days and builds than the final pair.** Compare the two "final" columns with each other (same build, same session); compare the earlier columns only for large effects.
  - **Example:** J3 detail is 775 ms after Phase 3 and 833 ms on the step 1 build. That gap is between sessions, not a regression. Flag off vs on on one build: ≈.
- **The only slower result is on purpose.** On the new `/daos`, search results show ~200 ms later for SM and ST because of the 300 ms debounce. INP, the budget metric, is unchanged.
- **Comparing paths needs alternating order.** The first step 2 run showed SM/ST login 160–256 ms slower with the flag on. It came only from running second against a warmed API, and disappeared with the order reversed.

**Lighthouse (Phase 7 check) agrees** (`raw/fitness/lighthouse-flag-on.md`, median of 3, desktop, no throttling):

| Page | Flag on | Flag off |
|---|---:|---:|
| Page | Flag on, run 1 | Flag on, run 2 | Flag off |
|---|---:|---:|---:|
| `/login` | 448 ms | 459 ms | 445 ms |
| Admin `/daos` | 603 ms | 568 ms | **7,318 ms** |
| SM `/daos` | 473 ms | 636 ms | 929 ms |
| Admin `/dashboard` | 608 ms | 687 ms | **4,408 ms** |
| SM `/dashboard` | 564 ms | 595 ms | 1,296 ms |
| SM `/dao/[id]` | 844 ms | 959 ms | — |
| **Admin `/dao/[id]`** | **5,542 ms** | **6,152 ms** | — |

- **Detail page:** the flag doesn't change it, so it has no flag-off column.
- **Outlier:** one SM detail run took 7,691 ms (the other five: 809–1,894 ms). Not investigated; the median is what's budgeted.
- **Sources:** run 2 is `raw/fitness/lighthouse-flag-on.md`; flag off is `raw/fitness/lighthouse-flag-off.md`.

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
- **Accepted:** steps 1–2 built behind `PER_VIEW_DATA`.
- **Not started:** steps 3 (detail by id) and 4 (role dashboards).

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

**Equivalence evidence:**
- **Old paths:**
  - 152/152 contract responses, at every commit and again in the Phase 7 check (`raw/contract-ci/contract.txt`);
  - the `/daos` and `withAuth` characterization tests (16) and the pending-actions widget characterization tests (15 fixture projects, mutation-checked), unchanged since Phase 5.
- **New paths:**
  - paged summary vs the client rules: 339 filter combinations × 8 users, 61,620 rows, 1,469 pages, Export and past-end pages, **0 differences** (`migration/step1-summary-comparison.md`; re-run in Phase 7: `raw/contract-ci/summary-paged.md`);
  - pending-action-projects vs `/projects` filtered and projected: identical for all 8 users (`migration/step2-pending-actions-comparison.md`, `raw/contract-ci/pending-actions.md`);
  - the same widget fixtures through the new input;
  - browser: the same 1,152 Admin actions in the same order, off → on → off.
- **One intended difference:** projects without a project master show on the new `/daos` instead of putting the page in its error state.

**Rollback:**
- **How:** turn the flag off. There's no schema or data change.
- **Rehearsed** in the browser for both steps: `migration/step1-rollback-browser.md`, `step2-rollback-browser.md`.
- The canary plan and its automatic-rollback thresholds are in `migration/STEP1.md`.

**Load curve before / after** (stepped 1 → 100 VUs, p95 ms and req/s; files: `raw/load/baseline`, `raw/load/after-phase3`, `raw/load/final-per-view`):

| VUs | Baseline p95 · req/s | After local fixes p95 · req/s | **Final (flag on) p95 · req/s** |
|---:|---|---|---|
| 1 | 90 · 2.9 | 59 · 3.2 | **44 · 3.5** |
| 5 | 90 · 13.0 | 87 · 13.3 | **43 · 13.9** |
| 10 | 118 · 27.7 | 92 · 27.0 | **43 · 28.4** |
| 20 | 174 · 52.0 | 89 · 55.5 | **47 · 57.9** |
| 35 | 241 · 90.9 | 112 · 96.6 | **64 · 98.9** |
| **50** | **403 · 123.0** | 120 · 141.8 | **73 · 147.6** |
| 75 | 1,595 · 103.4 | 151 · 197.4 | **76 · 217.5** |
| 100 | 2,312 · 119.7 | 261 · 260.3 | **141 · 280.4** |

**Resources at 50 / 100 VUs:**

| | Baseline | After local fixes | Final |
|---|---|---|---|
| API CPU (cores) | 4.9 / 5.5 | 3.2 / 6.1 | **2.1 / 4.5** |
| SQL CPU (cores) | 3.0 / 3.3 | 1.3 / 3.0 | **1.1 / 2.5** |
| Machine CPU | 82 / 91 % | 60 / 94 % | **49 / 81 %** |
| GC pause | 19 / 22 % | 11 / 21 % | **8 / 15 %** |

Errors: 0 at every step, in every run.

**Knee:**
- **Baseline:** 35 VUs, and throughput *fell* after 50 VUs.
- **Final:** throughput still grows with load (+47 % from 50 to 75 VUs, +29 % from 75 to 100). The "knee at 100 VUs" that `summarize_k6.py` reports comes only from its 2× rule against a very low 1-VU p95 of 44 ms.
- **Capacity on this box:** ≈ 2.3× the baseline's peak throughput. The machine is at 81 % CPU at 100 VUs, so the next limit is again the shared CPU.

**Run conditions:**
- One run, seeded (`randomSeed`); the baseline stepped run was unseeded (`raw/README.md`). The step differences are far beyond the unseeded spread (365–672 ms at 50 VUs).
- The final run was against a long-running Release API on a freshly rebuilt DB, not a freshly started API (§5 caveats).

**Per endpoint at 50 VUs (final stepped run):**
- `projects` p95 is **396 ms**.
- The Admin-only calls look slower here: `recent-history` 423, `pending-action-projects` 557 ms. They come from the single Admin VU, though: **4 samples** per 75 s plateau, so "p95" is the slowest single call. The 165 s bench runs (12–14 samples) gave 232–295 and 86–134 ms.
- **`projects` p95 per role** (both step 2 bench runs, then this run):

  | Role | p95 |
  |---|---|
  | **Admin** | **2.7–3.1 s** (121 MB, only on its detail-page views) |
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
| Lighthouse LCP budget | `SIGAO-3/scripts/perf/lighthouse-budgets.mjs`, `budgets.json` (`npm run check:lighthouse`) | median LCP ≤ 2.5 s on `/login`, `/daos`, `/dashboard` and `/dao/[id]` (Admin, busiest SM); Admin `/dao/[id]` on a ratchet (≤ 7.5 s) until ADR 0002 step 3 | 6 pages 459–959 ms; Admin detail 6,152 ms | flag off: Admin `/daos` 7,318, Admin `/dashboard` 4,408 ms, exit 1 |
| Bundle budget | `SIGAO-3/scripts/perf/check-bundle-budgets.mjs` (`npm run check:bundle`) | First Load JS per route ≤ end-of-engagement size + 5 % (e.g. `/daos` 213 kB, `/dao/new` 231 kB); every page must have a budget | 21 routes within budget (104.6–219.6 kB) | (budget arithmetic; a page without a budget fails) |
| Import cycles | `SIGAO-3/.dependency-cruiser.cjs` + `.dependency-cruiser-known-violations.json` (`npm run check:deps`) | no cycles beyond the 27 known (all via `lib/types.ts`) | 0 new, 27 known | — (dependency-cruiser's baseline mechanism) |
| No new readers of the global project list | same config, rule `no-new-project-list-readers` | only today's legacy modules may import `stores/project-store` | 0 violations | a new page importing the store: exit 1 |
| Migrated paths stay migrated | `SIGAO-3/src/test/architecture/per-view-data.arch.test.ts` (part of Vitest) | `ServerPagedDaosPage` uses no project store; the pending-actions widget reads `projects` only through its seam; the Admin `Dashboard` never reads `projects` | 6/6 (3 rules + 3 detector checks) | a store read injected into `ServerPagedDaosPage` and into `Dashboard`: 2 failures |
| API layers | `perf/scripts/check_api_layers.py` | controllers never reference `AppDbContext` or the repositories; no new Services → Data or Repositories → DTOs references (ratchet) | 194 files, 0 violations | a controller referencing `AppDbContext`: exit 1 |
| API latency budget | `perf/ci/api-budget.sh` (k6 thresholds in `load/k6-stepped.js`, `BUDGET=1`) | 50 VUs: p95 ≤ 300 ms overall and per endpoint, 0 failed requests; `projects` ratchet ≤ 400 ms | flag on: 60 ms overall, `projects` 382 ms | flag off: `projects` 440 ms, k6 exit 99 |
| API contract and equivalence | `perf/ci/contract-check.sh` | 152 responses = reference; paged summary = `/daos` rules; pending actions = `/projects` projection | 152/152, 0 differences, identical | one reference hash altered: 151/152, exit 1 |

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
- **Local runs were made on the parent session's long-running Release API, not a freshly started one.** This session couldn't restart it. The API has no caches, so the contract results don't depend on it; latency numbers are on a warm API.

## 6. Expected real-user and canary metrics

From `migration/STEP1.md` / `STEP2.md`, for the canary cohort vs control. Absolute values will differ with production hardware:
- **Admin `/daos`:**
  - LCP from several seconds to under ~0.5–0.6 s, an order of magnitude;
  - INP from ~0.5–0.7 s to ~0.1–0.15 s.
- **SM/ST `/daos` LCP:** −40 to −60 %. Search results show ~0.2 s later (the debounce); INP unchanged.
- **Admin login → dashboard:** ~4.5 s → ~1.1–1.6 s.
- **API CPU** at the same traffic: ≈ −40 % (step 1 −30 %, step 2 a further −14 %).
- **`/projects` calls per session:** fewer for Admin and Consultant, and for anyone who lands on `/daos`.
- **SQL `RESOURCE_SEMAPHORE` waits:** should stay near zero. They went away with L3.
- **No change for J3/J4** (detail, upload) until steps 3–4. That includes the Admin detail page, which stays at several seconds: expect it in RUM as the slowest Admin page.
- **Automatic rollback thresholds:** `STEP1.md`. They need RUM (`web-vitals` → an API endpoint, tagged with role and cohort) and a per-user flag cookie. Neither is built yet; both are prerequisites of the canary.

## 7. Remaining risks and open items

| Risk / item | Impact | Status / next step |
|---|---|---|
| **Admin `/dao/[id]` LCP 5.5–6.7 s** (budget 2.5 s) | every DAO an Admin opens waits on the 121 MB project list; grows linearly with data | **open.** ADR 0002 step 3 (detail by id); Lighthouse ratchet ≤ 7.5 s until then. Your call |
| **`GET /projects` p95 345–396 ms at 50 VUs** (per-endpoint budget 300); per role, SOR ~540 and TP ~430 ms | role dashboards and the detail page wait on the full aggregate | **open.** ADR 0002 steps 3–4 remove it from those pages; k6 ratchet ≤ 400 ms until then |
| **S1: Server Actions are queued** one at a time per client, and each response is parsed and re-encoded as RSC on the shared server | small now (small payloads), but every new sequential read adds a round trip; Node CPU competes with the API and SQL on one box | ADR 0003 "keep"; re-open if J1 or `/daos` p95 passes 2.0 s, or if a page needs many parallel reads |
| **Single server with SQL Server Express** (S4) | API, Next.js and SQL share ≤ 4 SQL cores and a ~1.4 GB buffer pool; after Phase 3 the CPU knee is beyond 100 VUs, but data growth is linear (history, notifications) | the nightly Perf stage is the early warning. L6's indexes are the first lever if `my-notifications` grows; Express's caps are a cost decision outside this engagement |
| **Latent `projectMasterId: null` bug on the old `/daos` path** | one project without a master puts the whole old page into its error state | kept on purpose (old path pinned); disappears when the old path is deleted (`migration/CLEANUP.md`) |
| **Non-admin `recent-history` returns 0 items** for most users with the default `limit=5` | the dashboard's recent-activity widget is empty for most non-admins: it takes the 25 newest entries system-wide, then filters to the user's scope | existing behaviour, observed in Phase 3 and not changed (equivalence). A functional fix (filter, then take) changes the response and needs its own approval. `recent-history` is also the next-slowest endpoint (p95 232–295 ms) |
| **Unmerged e2e fix** `test/full-journey-sb-estimation` (SIGAO-3) | `full-journey` fails at "SM signs the DAO" on every commit (the spec predates `VALIDATION_ESTIMATION_SB`), so that journey isn't guarded | merge after review; until then the gate is "5 pass, full-journey fails at that step and nowhere earlier" |
| Canary prerequisites not built | the flag is build-time plus a per-browser override; RUM doesn't exist | per-user flag cookie and `web-vitals` reporting before stage 1 (`STEP1.md`) |
| Measurement environment | .NET 10 roll-forward vs net9.0 in production; k6 on the same box | before/after comparisons are valid; absolute numbers indicative |

## 8. Cleanup plan

`migration/CLEANUP.md`:
1. Run the canary to 100 % (`STEP1.md`).
2. Hold for **20 working days** with every rollback threshold green and the nightly Perf stage green.
3. Delete the old paths, step 1 first, one PR per step.
4. Delete the flag.
5. In the same PRs, tighten the fitness functions: remove the migrated modules from the dependency-cruiser allow-list, and lower the `projects` ratchet once steps 3–4 land.

`GET /projects` itself stays until steps 3–4.
