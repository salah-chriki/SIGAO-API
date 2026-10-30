# Phase 2 — Diagnosis: local or structural?

Status: **for review — nothing has been changed.** All evidence is in `../raw` (see `../raw/README.md`) or in this folder. Medians are over 5 runs. "Admin" is the widest data scope (all 5,000 projects); "SM" is the busiest reviewer (689 projects).

## What is over budget

| Journey | Metric | Baseline (median / p95) | Budget | Gap |
|---|---|---|---|---|
| J2 `/daos`, Admin | LCP | 8,736 / 9,048 ms | 2,500 ms | ×3.5 |
| J2 `/daos`, Admin | INP | 560 / 624 ms | 200 ms | ×2.8 |
| J1 login → dashboard, Admin | time to settled dashboard¹ | 5,534 / 5,683 ms | 2,500 ms (proposed) | ×2.2 |
| API, all journeys | p95 at 50 concurrent users | 403 ms | 300 ms | +34 % |

Everything else is within budget: SM and ST on J1–J4, J3, J4, and all LCPs other than Admin `/daos`.

¹ J1 is a soft navigation after the login form, so it has no LCP of its own. I propose holding it to the same 2.5 s; please confirm.

---

## J2 `/daos`, Admin: latency budget per hop (critical path)

Sources: `trace-J2-ADMIN.md` (Chrome trace, rep 1 — tracing adds ~3 %), `../raw/api-payloads.md`, `profile-admin-projects/`, `admin-projects-sql.txt`.

| # | Hop on the critical path | ms | Share | Evidence |
|---|---|---:|---:|---|
| 1 | validate, password-status, directions, divisions, users (5 sequential small calls) | ~40 | 0 % | trace: each 3–16 ms |
| 2a | `projects` Server Action → .NET API: SQL Server executes 5 statements | ~150 | 2 % | EF command log: 81–155 ms of a 2.4–4.1 s request (3–8 %) |
| 2b | same: read ~160k rows, materialise and track entities, fix up the graph, sort in memory | ~1,600 | 18 % | profile: "query" phase = 75 % of CPU; isolated call 2.05–2.29 s |
| 2c | same: map to DTOs and serialise 121 MB of JSON (26 % of it indentation) | ~150 | 2 % | profile: map 0.4 %, serialise 3.4 % |
| 2d | Next.js server: parse 121 MB of JSON and re-encode it as RSC | ~800 | 9 % | trace TTFB 2,912 ms minus API ~2,100 ms |
| 2e | stream the RSC payload to the browser and decode it | ~1,150 | 13 % | trace download 1,146 ms |
| 3 | page mounts only after the whole bootstrap has resolved (`withAuth` gate), so `summary` starts here | ~35 | — | `summary` sent 35 ms after `projects` finished, in every run |
| 4a | `summary` → API: loads **the same full graph again**, then projects it to 5 MB | ~1,800 | 20 % | isolated call 1.74–1.94 s; `ProjectService.GetProjectsSummaryAsync` calls `GetAllAsync()` |
| 4b | Next.js parse + RSC encode of 5 MB | ~200 | 2 % | trace TTFB 1,991 ms minus API ~1,800 ms |
| 5 | browser: decode, run filters/sort, render and lay out 5,000 rows (overlaps the tail of 4) | ~2,800 | 32 % | trace: long tasks of 1,627 ms (script) and 1,175 ms (704 ms Layout) before LCP |
| | **Total (trace run)** | **~8,970** | | median without tracing: 8,731 |

**INP 560 ms.** Each keystroke in the search box filters the 5,000 summary rows and re-renders a non-virtualised table. That costs 0.2–1.0 s of event handling plus style/layout per input in the trace. The same interaction costs 56 ms for the SM (689 rows) and 40 ms for an ST, so the cost scales with the number of rows rendered.

## J1 login → dashboard, Admin: budget per hop

| Hop | ms | Evidence |
|---|---:|---|
| login POST + password-status | ~260 | waterfall |
| directions, divisions, users (sequential Server Actions) | ~40 | waterfall |
| `projects` (hops 2a–2e above) | ~4,600 | waterfall |
| projectMasters ∥ notifications (overlap the `projects` stream) | ~0 | waterfall |
| kpis → recent-history (sequential) | ~210 | waterfall |
| **Total** | **~5,500** | median 5,534 |

With `SESSION_BOOTSTRAP` on (ADR 0001, one batched action) the median is **5,020 ms**: −514 ms, outside the IQR. The gain comes from removing the queued small calls. The 4.6 s `projects` hop is untouched.

## API under load: what pushes p95 past 300 ms at 50 VUs

Sources: `../raw/load/baseline/SUMMARY.md`, `../raw/load/flame-50vu/`, `sql-memory-grants.txt`.

**Per-endpoint p95 at 50 VUs:**
- `projects`: 745 ms
- `my-notifications`: 687 ms
- `summary`: 655 ms
- `recent-history`: 465 ms
- every other endpoint: ≤ 82 ms

All four slow endpoints load the user's **entire in-scope project graph**: projects, DAO, lots, bids, markets, history with users. Only `projects` returns it:

| Endpoint | Why it loads the full graph | Code |
|---|---|---|
| `projects` | it returns it | `ProjectRepository.GetByUserAccessAsync` / `GetAllAsync` |
| `summary` | maps the full graph down to ~12 fields per project | `ProjectService.GetProjectsSummaryAsync` |
| `my-notifications` | only to build a `HashSet` of accessible project ids | `NotificationService.GetByUserWithProjectAccessAsync` |
| `recent-history` (non-admin) | only to build a `HashSet` of accessible project ids | `ProjectService.GetRecentHistory` |
| `my-notifications/unread` | as `my-notifications`, and it returns tracked **entities**, so fix-up attaches the whole graph to each notification: **585 MB** | `NotificationService.GetUnreadByUserWithProjectAccessAsync` |

**Load arithmetic.** In the k6 mix, a page load issues `projects` + `my-notifications` (2 full-graph loads). `/daos` adds `summary` (3), and Admin's dashboard adds its own calls. That is about **2.4 full-graph loads per page view where 1 is needed** for the current UI, and 0 for views that only need ids or summaries.

**Where it saturates, at 50 VUs:**
- **API CPU (4.9 cores):** query/materialise 52 %, GC 16 %, serialise 3 %. Allocation is 887 MB/s and GC pause takes 19 % of the time.
- **SQL Server memory grants:** the root projects query *requests* ~605 MB per execution and *uses* 6 MB. It joins 6 tables, including all `Users` columns (`PasswordHash`, tokens, all `nvarchar(max)`), and sorts with 8 Sort operators. Express caps the buffer pool at ~1.4 GB, so only one or two of these run at once: `RESOURCE_SEMAPHORE` waits total 7,100 s over the 35–100 VU half, and average elapsed is 583 ms against 36 ms of CPU.
- **SQL waiting on the API to read results:** `ASYNC_NETWORK_IO`, 1,670 s, because the API is CPU-bound.

---

## Classification of every major cost

**LOCAL** = fixable in place, with no change to the system's shape. **STRUCTURAL** = caused by how the system is put together. Candidate fixes are listed only to make the classification concrete; none are applied.

| ID | Cost | Class | Evidence | Candidate fix (Phase 3 / 4) |
|---|---|---|---|---|
| **L1** | `my-notifications`, `my-notifications/unread` and non-admin `recent-history` load the full project graph to get an id set; `unread` serialises tracked entities (585 MB) | LOCAL | code above; p95 687 / 465 ms at 50 VUs; 585 MB response | id-only access query (`Projects.Where(scope).Select(p => p.Id)`); map `unread` to `NotificationDto` |
| **L2** | `summary` loads the full graph, then discards most of it | LOCAL | code; Admin 1.74–1.94 s; p95 655 ms | dedicated projection query for the summary fields + document counts |
| **L3** | root projects query: ~605 MB grant requested vs 6 MB used (wide `Users` row and 8 sorts) | LOCAL | `sql-memory-grants.txt`, `top-grant-query.sqlplan`; `RESOURCE_SEMAPHORE` 7,100 s | stop joining full `Users` rows (mappers read only `FullName` and `Role` of initiators and history users), and sort narrow keys |
| **L4** | change tracking and graph fix-up on read-only paths | LOCAL | profile: `StartTrackingFromQuery` 5 %, fix-up inside "query" | no-tracking reads with explicit grouping (the repository currently relies on tracking for fix-up) |
| **L5** | `WriteIndented = true`: 26 % of response bytes are whitespace, everywhere | LOCAL | `api-payloads` check; `Program.cs:43` | turn it off. JSON semantics are unchanged, so no client is affected |
| **L6** | no index for `Notifications(UserId)`; `Projects(DivisionId/DirectionId)` without includes | LOCAL | missing-index DMV: 74 % / 17 % estimated impact, 6.6k / 14.5k seeks | add the indexes (expand-only migration) |
| **L7** | `password-status` called 2–3× per page | LOCAL | every waterfall | dedupe the `usePasswordStatus` / `withAuth` / store calls |
| **L8** | Admin `/daos` INP: 5,000-row table re-rendered on every keystroke, not virtualised | LOCAL | INP 560 ms vs 56 ms at 689 rows; Layout 704 ms | `useDeferredValue` for the search, virtualise the table rows |
| **S1** | **data path through Next.js Server Actions.** The client queues actions one at a time, so the `Promise.all` bootstrap runs sequentially. Every response is parsed and re-encoded as RSC in Node, then decoded on the client's main thread | STRUCTURAL | `auth-store.ts` uses `Promise.all`, yet the waterfall is sequential; +~0.8 s TTFB and ~1.1 s decode on 121 MB; ADR 0001's batching (flag on) recovers only 0.1–0.5 s | Phase 4 ADR (e.g. browser → `/api` rewrite for reads, which streams bytes without re-encoding; or keep and shrink payloads) |
| **S2** | **"load everything into a global store" data model.** Every hard navigation loads the user's whole in-scope project aggregate (full history, lots, bids, markets); pages derive their views client-side. The detail page `find`s one project in that list; `/daos` filters all rows in the browser | STRUCTURAL | payloads 121 MB / 9.8 MB / 6.5 MB / 3.7 MB by role; `app/dao/[id]/page.tsx:56-60`; out-of-scope id shows "not found" instead of 403; payload grows linearly with data | Phase 4 ADR (per-view endpoints: list/summary projection with server-side filter and pagination, detail by id; the store keeps only what a view needs) |
| **S3** | **page data gated behind the global bootstrap**: `withAuth` renders a skeleton until `restoreSession` has fetched every dataset, so page-specific requests start only after the largest one | STRUCTURAL (follows from S2) | `hooks/withAuth.tsx`; `summary` always starts ~35 ms after `projects` ends | resolved together with S2 (render after validate; each page fetches what it needs) |
| **S4** | shared-resource contention: API and SQL Server on one CPU budget; SQL Express memory cap | STRUCTURAL / environmental | 82 % machine CPU at 50 VUs; `RESOURCE_SEMAPHORE` | mostly downstream of S2 + L3 volume; depends on production hardware (question below) |

**Not costs (explained during diagnosis):**
- **J3 "consult documents" 2.9 s is a harness artifact.** Playwright waited 2.5 s for stacked toasts to stop covering the last download button; the click plus download then took 87 ms (`J3` probe). The real time is ~0.4 s. Toasts covering an action button are worth a UX note, but they are not a performance cost.
- **`DynamicMethod.CreateDelegate` at 10 % of CPU is most likely a symbolisation artifact.** The frame sits directly under EF's compiled shaper (`lambda_method2040`) in the history `LoadAsync`. The DbContext is registered normally (no `ReplaceService`, no model-cache-key override), so the model is not rebuilt per request. The time is materialisation of ~114k history rows with users. Confidence: medium; to be checked after L4.
- **Bundle size is not a cost.** First-load JS is 103–218 kB per route.

## What local fixes alone should achieve, and what they won't

Rough predictions, to be checked one commit at a time in Phase 3:

- **API at 50 VUs.**
  - L1 + L2 remove ~1.4 of the ~2.4 full-graph loads per page view, so API CPU and SQL work per page view should fall by roughly half (≈ 1 / 2.4).
  - L3 removes the memory-grant queue that dominates elapsed time under load.
  - **Expected: p95 under 300 ms at 50 VUs, and the throughput knee moved well past 50 VUs.**
- **J1 / J2 for SM and ST** improve modestly; they are already within budget.
- **J2 Admin will very likely stay over budget after local fixes.**
  - L2 and L5 take ~1.5 s off `summary`.
  - The bootstrap still moves a ~90 MB (121 MB without indentation) `projects` payload through the Server Action hop and decodes it on the main thread before the page can mount. That is S1 + S2 + S3: ~4–5 s that local fixes do not remove.
- **J1 Admin likewise stays over budget** (`projects` hop ≈ 4 s).

So I expect Phase 3 to bring the API within budget, and Phase 4 to need ADRs for **S1** and **S2/S3** for the Admin journeys.

## Questions before Phase 3

1. **J1 budget.** Should "login → dashboard settled" also be held to 2.5 s?
2. **Production hardware.** Is production SQL Server also Express? How many cores and how much RAM do the API and the database have, and are they on separate machines? This decides whether S4 is real in production or only a property of this test machine.
3. **Data staleness** (for Phase 4 options; repeated from Phase 1). Workflow stage and approvals: always fresh. Permissions and scope: next request. Dashboards: 30–60 s. Notifications: a few seconds. Directions and divisions: minutes. Correct?
4. **`/notifications/my-notifications/unread`.** The UI doesn't use it. Fix it (L1), or remove it?
