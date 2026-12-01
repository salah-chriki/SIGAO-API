# ADR 0002 — Per-view data instead of a global "all projects" store

**Status:** **accepted** (2026-10-30); steps 1–4 built (`../migration/STEP1.md`–`STEP4.md`); the old paths and `PER_VIEW_DATA` removed 2026-11-04, before any canary (`../migration/CLEANUP.md`); step 4 tested but not yet measured · **Date:** 2026-10-30 · **Covers:** S2 + S3 in `../diagnosis/REDIAGNOSIS.md`

## Problem and evidence

Every hard navigation loads the user's **entire in-scope project aggregate** into `useProjectStore`: every project with its DAO, lots, bids, markets, contracts and history. `withAuth` renders nothing until that load has finished, and pages then derive their views from the store on the client.

| Evidence | Source |
|---|---|
| `/projects` is **121 MB** for Admin (5,000 projects), 9.8 MB for the busiest SM, 6.5 MB for an ST | `raw/api-payloads.md` |
| That one call is **≈ 88–90 % of the bytes** of a non-Admin page load: SM 9.8 MB vs ~1.4 MB for every other bootstrap call combined; ST 6.5 MB vs ~0.7 MB | same |
| Admin `/projects` costs **2.0–2.5 s at the API** (EF materialisation of ~160k entities), then **3.9–4.9 s** to reach the page through the Server Action hop (bimodal) | `raw/journeys/after-phase3`, `diagnosis/profile-admin-projects` |
| Page data waits behind it: `/daos` asks for `summary` only after the bootstrap resolves (4.0–5.0 s in), and `summary` then takes 2.6 s in the browser although the API serves it in ≤ 0.19 s | `REDIAGNOSIS.md` |
| Admin's landing views don't use that list. The dashboard reads KPIs, recent history and a pending-actions widget (stage and market contract flags only); `/daos` reads `summary` | `app/dashboard/components/dashboard.tsx`, `components/admin/dashboard/pending-actions-widget.tsx`, `app/daos/page.tsx` |
| The detail page finds its project in the list (`app/dao/[id]/page.tsx:56-60`), so an out-of-scope id shows "not found" | Phase 2 |
| Admin `/daos` renders all 5,000 summary rows; each keystroke costs 0.5–0.8 s (INP), and deferring didn't remove it | `fixes/LOG.md` L8 |
| After Phase 3, `projects` is the slowest endpoint under load (p95 405 ms at 50 VUs; next is recent-history at 302 ms) | `raw/load/after-phase3` |

**Over budget because of this:**
- Admin `/daos`: LCP 6.8–8.7 s, INP 552–744 ms.
- Admin login → dashboard: 4.8 s (budget 2.5 s).

The payload grows linearly with the data: at the 12-month projection, this is the path that degrades.

## Options

### Option 1 — Keep the current architecture

Keep loading the full aggregate. Possible local additions: virtualise the `/daos` table (declined in the Phase 0 addendum), compact JSON (L5: no measurable gain).

- **Latency.** Admin `/daos` LCP stays at 6.8–8.7 s and J1 Admin at ~4.8 s; both over budget. INP is unchanged without virtualisation.
- **Capacity.** As measured after Phase 3: 260 req/s at 100 VUs, CPU-bound on the shared box. The cost per page view grows linearly with the projects in scope. At +50 % data, Admin `/projects` is ~180 MB, ~3–3.8 s at the API alone.
- **Consistency.**
  - Within one hard load, the store is a single snapshot.
  - It is **not refreshed on client-side navigation** (`_hydrated` guards `fetchProjects`), so views can show stale stages until a reload. This conflicts with "workflow stage: always fresh".
- **Failure modes:** none new. A failed `projects` load leaves every page empty.
- **Operational burden, cost, migration effort:** none.
- **Reversibility:** n/a.

### Option 2 — Per-view endpoints; each page fetches what it shows (recommended)

1. **`projects` leaves the start-up datasets.** Small reference datasets (directions, divisions, users, project masters, notifications) stay. `withAuth` needs no change: it already renders after `validate`. The wait on `/daos` comes from the browser not committing the page until the in-flight `projects` Server Action finishes (`../diagnosis/s3-mount-probe.md`), so taking that action out of the start-up removes the wait.
2. **New read endpoints, each returning exactly what one view renders, with the user's access scope applied on the server:**

   | Endpoint | Used by | Content |
   |---|---|---|
   | `GET /projects/summary?search=&directionId=&stage=&projectMaster=&page=&pageSize=` | `/daos` | today's `ProjectSummaryDto` items + total count. Filtering, sorting and paging move to the server; the filter dropdown options come from a small `…/summary/facets` call |
   | `GET /projects/{id}/full` | `/dao/[id]` and the role views | **the same `ProjectDto`** as one element of today's `/projects`. 403 when out of scope, instead of today's client-side "not found" (documented behaviour change) |
   | `GET /projects/pending-actions` | Admin pending-actions widget, role dashboards | the rows each widget lists (stage, market contract flags, names) for the user's scope |
   | `GET /projects/kpis`, `/recent-history`, `/summary` | dashboards, `/overview` | unchanged (already narrow after L2) |

3. **Pages that genuinely analyse everything keep using the full list,** loaded on that page only: `/reports`, `/projects-cadres/[id]`.

**Predicted latency.** Anchored on measured runs of similar size, not modelled:

| Journey | Today | Predicted | Arithmetic |
|---|---|---|---|
| Admin `/daos` LCP | 6,828 ms | **≈ 550–900 ms** | validate + small bootstrap ≈ 0.1 s; first page of 50 rows ≈ the ST's whole summary today (53 rows): ST `/daos` LCP is **564 ms** measured. Admin adds a server-side filter over 5,000 projects: the summary projection is **0.10–0.15 s** for all 5,000 rows (L2), so ≤ 0.15 s for one page. Total ≈ 0.56 + 0.15 + ≤ 0.2 s (facets) ≈ 0.9 s at worst |
| Admin `/daos` INP | 552 / 744 ms | **≈ 30–60 ms** | SM INP today, with 689 rows and L8, is 32 / 40 ms; a 50-row page renders less than that. Each keystroke becomes a debounced server query (≈ 20–60 ms at the API), off the input's critical path |
| J1 Admin login → dashboard | 4,835 ms | **≈ 0.9–1.2 s** | login 0.22 s + password-status + small bootstrap ≈ 0.1 s + kpis 0.08 s + recent-history 0.17 s (sequential, as today) + pending-actions ≈ 0.1–0.2 s (one projection over stage and market flags, like L2) ≈ 0.7–0.8 s, + client render |
| J3 detail (SM) | 775 ms | ≈ 500–650 ms | today's bootstrap includes the SM's 9.8 MB `projects` (≈ 360 ms of the waterfall); `…/full` for one project is a few KB |

**Predicted capacity.**
- `projects` is ≈ 88–90 % of a non-Admin page view's bytes, and the full graph is the main CPU cost at the API (Phase 2 profile: query + materialise ≈ 52 % of CPU at 50 VUs, most of it this graph).
- Removing it from all but `/reports` and `/projects-cadres/[id]` should roughly **halve API CPU per page view**.
- Expectation at the target load: the 50-VU p95 (120 ms) goes down, and the CPU knee moves well beyond 100 VUs on the same box. That matters with production on one server.
- This is to be measured, not assumed. The prediction is accepted if the 50-VU bench shows p95 ≤ 120 ms and API CPU at least 30 % lower.

**Consistency and staleness.**
- **Fresher than today:** every view fetches on navigation, where today a client-side navigation reuses the list loaded at the last hard load. This matches "workflow stage: always fresh". No caching is introduced.
- Two widgets on one page can momentarily disagree (fetched a few ms apart). Mutations already re-fetch (`transmit-to-ce` re-requests `projects` today); they would re-fetch the affected view instead.

**Failure modes.**
- More requests per navigation: a failure becomes partial (one widget errors, the page renders), where today one failure blanks everything.
- Paging changes "Export CSV/Excel" on `/daos`, which today exports the filtered client list. Export needs its own server endpoint (or the unpaged summary) to keep exporting all filtered rows.
- Out-of-scope detail shows 403 instead of "not found".

**Operational burden:** none new. Same processes, same database, no cache.

**Cost:** none (no infrastructure).

**Migration effort.**
- `withAuth` needs no change (see S3 correction above).
- 26 frontend files reference the store. The six role DAO views keep receiving a `Project`, now from `…/full`, so their internals don't change.
- Estimate:
  - backend: 3 endpoints;
  - frontend: the store's fetch layer and start-up datasets, `/daos` (paging and filters), the Admin widget, 6 role dashboards, the detail page.
- Done one page at a time.

**Reversibility:** high. A `PER_VIEW_DATA` feature flag, per page and in the store, keeps the old bootstrap-and-derive path until each page is proven (Phase 6).

### Option 3 — Keep the global store, but make its list slim

Replace the bootstrap's full `projects` with a slim list (id, names, stage, direction/division, dates, market contract flags: what the dashboards filter on), and load the full `Project` lazily on the detail page.

- **Latency.**
  - Admin slim list ≈ 5,000 × ~0.4 KB ≈ 2 MB. API ≈ 0.15–0.25 s (L2-like projection); Next hop and decode ≈ 0.1–0.3 s. So J1 Admin ≈ 1.1–1.5 s, within budget.
  - `/daos` LCP ≈ 1.2–1.8 s: summary still loads all 5,000 rows after the bootstrap gate, and 5,000 rows are rendered.
  - **INP stays ~0.5–0.8 s (over budget)** without virtualisation or paging.
- **Capacity:** most of Option 2's gain (the graph is gone), but Admin still moves ~2 MB plus 5 MB per page view.
- **Consistency:** same staleness on client navigation as today. The slim list is fetched once per hard load.
- **Failure modes:** components typed against the full `Project` can read fields the slim list lacks (`history`, `lots`, `bids`), silently showing empty values. This needs a separate type to catch it at compile time.
- **Operational burden, cost:** none.
- **Migration effort:** smaller than Option 2 (no paging, no `withAuth` change). Dashboard filters stay client-side.
- **Reversibility:** high (flag on the bootstrap dataset).

## Recommendation

Scored against the ranked attributes, best = 3:

| Attribute (rank) | Option 1 — keep | Option 2 — per-view data | Option 3 — slim global list |
|---|---|---|---|
| 1. Fresh data | 1 (stale on client navigation) | **3** (fetch per view, no cache) | 1 (as today) |
| 2. Latency vs budgets | 0 (J1, J2 Admin fail) | **3** (all budgets, with margin) | 2 (LCP passes, Admin INP fails) |
| 3. Simplicity | 3 | 2 (more endpoints; less client logic) | 2 (two `Project` shapes to keep apart) |
| 4. Cost | 3 | 3 | 3 |

**Recommendation: Option 2.** It is the only option that meets all budgets, including Admin INP without virtualisation, which you declined. It also improves the top-ranked attribute instead of trading it away.

**Delivery order** (each step behind `PER_VIEW_DATA`, measured, and reversible):
1. `/daos` with server-side paging, and `projects` out of the start-up for pages that don't use it.
2. Admin dashboard pending-actions.
3. Detail by id.
4. Role dashboards.

Step 1 alone should bring both Admin budgets (J1 and J2) within reach. Steps 2–4 then remove `projects` from the bootstrap entirely.

**Before implementation (Phase 5):**
- Characterisation tests for the `/daos` filter semantics: search matches name, reference and initiator, case-insensitive; the filters combine; newest first.
- Characterisation tests for the pending-actions widget's per-stage rules.
- Contract tests for the new endpoints against today's `ProjectSummaryDto` / `ProjectDto`.
