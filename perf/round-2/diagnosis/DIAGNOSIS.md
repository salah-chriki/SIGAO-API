# Round 2 — Phase 2: diagnosis

> **Phase 3 outcome (2026-11-08):** D1, D3 and D4 (project masters) fixed and kept; all Phase 0 budgets are met on
> the final code; D4's summary query left as is; D2 needs a decision. Results and the re-diagnosis:
> `../fixes/LOG.md`. Correction found in Phase 3: J2 never opened the project filter, which took ~420 ms INP for
> Admin, so D1 was larger than measured below.

Baseline: `../raw/README.md` (SIGAO-3 `856c347`, SIGAO-API `0b18f63` code, `SIGAO_DB_PERF_R2`). Nothing has been
changed in the application. Every number below is median / p95 over 5 measured runs unless stated.

## Summary

| # | Problem | Budget | Over by | Class | Confidence |
|---|---|---|---|---|---|
| D1 | Admin `/daos` INP | INP ≤ 200 ms | p95 208–216 ms (3 sets) | **LOCAL** | proven by experiment |
| D2 | Bundle growth on `/dashboard`, `/profile`, `/dao/[id]` | round-1 bundle budgets (CI) | +2.6 to +7.9 kB | **LOCAL** | high (module-level attribution still to do) |
| D3 | `recent-history`: slowest endpoint, largest SQL memory grant, sets the load knee with D4 | API p95 ≤ 300 ms (within: 167–212) | not over; closest to budget | **LOCAL** | high |
| D4 | Oversized memory grants on the summary / facets / projectMasters queries | capacity (knee 300–400 VUs vs 50 budgeted) | not over | **LOCAL** | medium (plans not yet read) |
| S1–S3 | Structural observations (below) | none over budget | — | STRUCTURAL | — |

**No journey is over budget for a structural reason.** The only Phase 0 budget missed (D1) is a rendering cost in
one component. Every structural property found (sequential Server Actions, the single shared server, the client
holding every project master) costs time or capacity but stays inside the budgets at the measured scale. So, per the
brief, there is no case for Phase 4 ADRs this round unless you want one for S1–S3 on other grounds (growth, cost).

---

## D1 — Admin `/daos` INP (over budget at p95)

### Latency budget of the slow interaction

The slowest interaction in every Admin run is opening the stage filter (`filter-stage` step). Trace of set A run 1
(`trace-J2-ADMIN.md`, `cpu-J2-ADMIN.md`):

| Hop | ms | Evidence |
|---|---:|---|
| Input delay (main thread busy when the click arrives) | ≈ 0–30 | the `pointerdown` handler runs in 27 ms |
| **Processing: `pointerup` handler and the re-render it triggers** | **176** | one 177 ms long task, `EventDispatch` → React render |
| Presentation (layout, paint) | small | INP total 168–216 |
| **INP** | **168–216** | budget 200 |

No network request is on this path: the hop is entirely main-thread rendering.

### What the processing time is

- **The project filter renders one Radix `SelectItem` per project master that has a DAO: 2,658 for Admin**, 230 for
  the busiest SM (`SIGAO_DB_PERF_R2`). Radix `Select` renders its items even while closed (to resolve the selected
  label), so every re-render of the page reconciles all 2,658.
- CPU samples (`cpu-J2-ADMIN.md`): ~570 ms of each run's 1.2 s of JS is React reconciliation with no app frame, and
  the hottest app frames are Radix `SelectItem` / `SelectItemText` (chunk `2592`). The same pattern appears in each
  window: three ~87 ms tasks while typing "lab" (one per keystroke), 262 ms when results arrive, 177 ms on the filter
  click.
- Per run: **~1.0 s of long tasks and a 72–101 MB heap for Admin, 0 ms and 15 MB for the SM** on the same page.

### Proof (controlled experiment, no app change)

`journeys.mjs` with `CAP_PROJECT_MASTERS=20` rewrites the `projectMasters` Server Action response in the browser so
the filter has 20 options; everything else (build, data, API, page) is identical. Four alternating sets, Admin J2 × 5
(`../raw/journeys/exp-masters/`):

| Set | INP | filter-stage step | long tasks / run | heap |
|---|---|---|---|---|
| control | 200 / 216 [176–216] | 679 / 716 | 997–1,039 ms | 72–101 MB |
| **20 options** | **24 / 32** [24–32] | 366 / 570 | **0 ms** | **10–14 MB** |
| control | 184 / 184 [168–184] | 585 / 691 | 959–1,058 ms | 72–84 MB |
| **20 options** | **24 / 32** [24–32] | 370 / 374 | **0 ms** | **9–10 MB** |

The option count explains all of the long-task time and the INP excess. Ranges don't overlap.

### Classification: LOCAL

Fixable inside `src/app/daos/page.tsx` without changing what the page fetches or how it's served, for example:
render the project options only while the list is open (or virtualise them), or replace the 2,658-entry `Select`
with a searchable combobox. Candidates and their measurement are Phase 3.

**Why it was 120 ms at the end of round 1:** the same `Select` with the same facet logic was on round 1's flag-on page
(`4dfe247`), on data of the same shape. What else differs (browser/Playwright version, `.NET 9.0.0` vs 10, page
changes 2026-11-01 → 04: pagination through the router, full-width tables, removal of the old page's
`useDeferredValue`) hasn't been isolated; it doesn't change the cause or the fix.

---

## D2 — Bundle budgets (round-1 fitness function)

| Route | Round 1 end: page / first load | Now | Budget | Over |
|---|---|---|---|---|
| `/dashboard` | 18.7 / 198 kB | 23.8 / 218 kB | 210 | +7.9 |
| `/profile` | 6.95 / 132 kB | 6.79 / 143 kB | 140 | +2.7 |
| `/dao/[id]` | 4 / 151 kB | 7.46 / 163 kB | 160 | +2.6 |

- **Shared growth (all three, ~11 kB):** the app header's stack, loaded on every app page outside the root layout:
  chunk `218` (header: navigation, notifications panel, account menu), Radix `DropdownMenu` (`9308`, 7.8 kB gz) and
  Radix Popper (`9881`, 10.3 kB gz). Header, account menu and notifications popover changed in `acc9c95`, `b29f928`
  (session-expiry warning), `9f1be49` and `856c347`.
- **Page growth:** `/dashboard`'s own chunk +5.1 kB; `/dao/[id]` +3.5 kB (reworked DAO page, `9f1be49`).
- Not the Documents v2 preview libraries (lazy only, `../raw/bundle/SUMMARY.md`).
- **Classification: LOCAL** (imports and code splitting). Module-level attribution needs a round-1 build to diff
  against (`npm run build:analyze` on `4dfe247` and HEAD); planned as the first Phase 3 step for D2.
- User impact today: none measurable (LCP 80–440 ms, budget 2,500).

---

## D3 — `recent-history` (within budget, closest to it; drives the knee)

### Latency budget (unloaded, `../raw/journeys/T-v2off/API-TRACE.md`)

| Hop | ms |
|---|---:|
| Kestrel → controller → service | ≈ 3 |
| **One SQL query** | **169** |
| Second query (accessible project ids, non-admin) | ≈ 2 |
| Mapping, JSON | ≈ 3 |
| **Server total** | **177 / 192** |

At 50 VUs: p95 167–212 ms (budget 300). Under load it is the query that holds the largest memory grant
(`../raw/load/stepped-extended/sql-memory-grants.txt`: **granted 641 MB, used 56 MB**, 12.7 s average at 100 → 600 VUs)
and the endpoint that collapses first (p95 30 s at 600 VUs).

### Cause

`ProjectHistoryRepository.GetRecentHistory`: `Include(User).Include(Project).OrderByDescending(CreatedAt).Take(n)`.
- `ProjectHistories` has **no index on `CreatedAt`** (only `Id`, `ProjectId`, `UserId`, `MarketId`), so SQL Server
  joins and sorts all 114k rows **with every `Users` and `Projects` column**, `nvarchar(max)` included, to keep 5–25.
  The grant is sized for that sort.
- For non-admins the service takes the newest `limit × 5` entries **system-wide**, then filters to the user's scope,
  so the widget is usually empty while paying the full cost (140 ms for SM / ST / CE, `../raw/api-payloads.md`).
  That is a functional bug (round 1, §7) as much as a cost; fixing it changes responses and needs your approval.

### Classification: LOCAL

An index on `CreatedAt` (and/or `Timestamp`; the missing-index DMV asks for `Timestamp` at 99 % impact) plus a
narrow projection removes the sort and the grant without changing the response. The scope fix (filter, then take)
is a separate, behaviour-changing decision.

---

## D4 — Oversized memory grants on list queries (capacity, not latency)

`../raw/load/stepped-extended/sql-memory-grants.txt`:

| Query (endpoint) | executions | granted | used |
|---|---:|---:|---:|
| `recent-history` (D3) | 21 | 641 MB | 56 MB |
| projectMasters list | 2–121 | 184–491 MB | 3–6 MB |
| `/daos` summary and facets | 3–8,225 | 151–235 MB | 2–8 MB |

- **Effect:** SQL Server Express caps query memory well below this (~1.4 GB buffer pool), so a handful of
  concurrent grants queue everything else: `RESOURCE_SEMAPHORE` is 13,047 s of the 100 → 600-VU run's waits, ~10× the
  CPU waits. This sets the knee at 300–400 VUs.
- **Budget impact:** none at the 50-VU budget point (p95 24–25 ms). It matters for growth headroom only.
- **Likely cause (to confirm from the plans in Phase 3):** the same shape as D3 and round 1's root query: sorts over
  rows carrying wide `nvarchar(max)` columns (descriptions, user records), which inflates the estimated row size.
- **Classification: LOCAL** (projection, indexes, sort keys). Medium confidence until the plans are read.

---

## Structural observations (none over budget; recorded for growth decisions)

| # | Property | Measured cost | Status |
|---|---|---|---|
| S1 | **Server Actions run one at a time per client**; every page bootstrap is a sequential chain (J1 Admin: login 188 → password-status 8 → directions 5 → divisions 5 → users 25 → projectMasters 96 → notifications 6 → kpis 63 → recent-history 161 → pending-action-projects 157 ms; ~870 ms of the 997 ms step) | J1 Admin 1.0 s of 2.5 s | round 1's ADR 0003 decided "keep"; its re-open trigger (J1 or `/daos` p95 > 2.0 s) is not met |
| S2 | **One server for API, Next.js and SQL Server Express** (Express caps SQL at 4 cores and ~1.4 GB) | knee 300–400 VUs; SQL at its 4-core cap by 400 VUs | headroom ≈ 6–8× the 50-VU budget point; cost decision |
| S3 | **The client holds every project master** (`projectMasters` store, loaded on every hard page load; Admin: 2,658+ used, 3,503 total). It feeds D1's option list and D4's 491 MB grant | 96 ms in J1 Admin; D1 | D1 can be fixed locally without changing it; changing what the store holds is a data-loading-shape question, only worth an ADR if D1's local fix proves insufficient |

## Per role (added after review: "did you measure for SM?")

Browser journeys: the SM (busiest in scope) is within every budget in J1, J2, J3 and J5 (`../raw/journeys/TABLE.md`);
its `/daos` filter has 230 project options and INP 32 / 56 ms, so D1 does not reach the SM at today's scope, but
the same component would for an SM whose scope grows to thousands of masters (D1's fix covers it).

API at 50 VUs (`../raw/load/PER-ROLE.md`, 4 runs): p95 over all calls is 29–31 ms for the SM and 22–25 ms for every
other non-admin role; Admin 103–119 ms. Endpoints at or above half the budget are all Admin's (`recent-history`
167–229, `/daos` summary and facets 122–166). Next highest outside Admin: SOR `dashboard-projects` 129–149 and TP
105–112, both within budget; not investigated further.

## Not problems (checked)

- **Documents v2:** 1 MB PDF painted in 235 / 255 ms (budget 1,000); 4 MB 328 / 353; no effect on J1–J3 when on.
- **`transmit-to-ce` 545 ms:** 400 ms is the deliberate debounce before the reference check (new since round 1),
  ~145 ms is work; no budget applies.
- **Download TTFB:** p95 5–7 ms at 50 VUs.

## Proposed Phase 3 (local fixes, one per commit, each measured) — for your go-ahead

1. **D1:** render the project options lazily (only while the list is open) or virtualise them; measure Admin J2 ×
   5 against control in alternating sets. Target: INP p95 ≤ 200 with margin.
2. **D3:** index `ProjectHistories(CreatedAt DESC)` with a narrow projection in `GetRecentHistory`; equivalence by
   API snapshot (same response bytes); measure the endpoint unloaded, at 50 VUs and the grant.
3. **D4:** read the plans of the projectMasters and summary queries; narrow projections / sort keys; same checks.
4. **D2:** build-analyze round-1 end vs HEAD, then split or lazy-load what grew; target back under the budgets.

Decisions only you can make: whether to fix the non-admin `recent-history` scope (changes responses), and whether
the API layer rule should accept ADR 0002 step 4's repository-level DTO projection.
