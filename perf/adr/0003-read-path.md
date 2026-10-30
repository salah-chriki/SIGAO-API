# ADR 0003 — How read data travels from the API to the browser

**Status:** proposed, awaiting approval · **Date:** 2026-10-30 · **Covers:** S1 in `../diagnosis/REDIAGNOSIS.md` · **Depends on:** ADR 0002

## Problem and evidence

All data reads go **browser → Next.js Server Action (`'use server'` `fetchFromApi`) → .NET API**, and back as RSC.

| Evidence | Source |
|---|---|
| The client queues Server Actions and dispatches them one at a time: the bootstrap's `Promise.all` of 6 fetches appears **sequential** on the wire | `stores/auth-store.ts` vs every waterfall in `raw/journeys` |
| In Node, every response is `JSON.parse`d and re-encoded as RSC, then decoded on the browser's main thread. Admin `/projects`: API 2.0–2.5 s, browser 3.9–4.9 s. Admin `summary`: API ≤ 0.19 s, browser 2.6 s | `REDIAGNOSIS.md`, `diagnosis/trace-J2-ADMIN.md` |
| The `projects` action is **bimodal** (~3.8 vs ~4.9 s) on every build, which points at the Node process (GC on a 121 MB string and its RSC encoding) | `REDIAGNOSIS.md` |
| Batching the small calls into one action (ADR 0001, `SESSION_BOOTSTRAP` on) saves **0.1–0.5 s** on login and nothing measurable on `/daos` | `raw/journeys/bootstrap-flag-on` |
| Production runs Next.js, the API and SQL Server Express **on one server** (Phase 0 addendum), so CPU spent re-encoding in Node competes with the API and the database | `PHASE0.md` |

**How much of S1 is left depends on ADR 0002:**
- **Without ADR 0002**, S1 adds ~2–3 s to the Admin journeys.
- **With ADR 0002**, the large payloads disappear. What remains is the per-action queueing (~5–15 ms per small call, a few calls in sequence per page) and Node CPU per request.

## Options

### Option 1 — Keep Server Actions for reads

- **Latency, with ADR 0002:**
  - The predicted Admin `/daos` LCP of ≈ 550–900 ms (ADR 0002) already includes today's Server Action overhead: its anchor, the ST's `/daos` at 564 ms, is measured through the same path.
  - J1 Admin ≈ 0.9–1.2 s.
  - Both within budget.
- **Latency, without ADR 0002:** Admin stays over budget whatever is done here (see ADR 0002, Option 1).
- **Capacity:** each read costs an extra parse + RSC encode in Node, small once payloads are small. It's unmeasured at the target load because k6 calls the API directly; to measure in Phase 6 if ADR 0002's results come in short.
- **Consistency:** unchanged (no caching).
- **Failure modes:** none new.
- **Operational burden, cost, migration effort:** none.
- **Reversibility:** n/a.

### Option 2 — Reads through the existing `/api` rewrite (client `fetch` with the bearer token)

`next.config.ts` already proxies `/api/*` to the API, and `auth/validate` and `password-status` use it today. Reads would call `fetch('/api/…')` from the stores; writes can stay Server Actions.

- **Latency.**
  - Concurrent requests replace the queue. The bootstrap's small calls overlap, which ADR 0001's measurement puts at ≈ 0.1–0.5 s saved per hard load.
  - The proxy streams bytes without parsing or re-encoding them, removing the Node hop's share. For the current Admin `projects` that's ≈ 0.8 s TTFB + ≈ 1.1 s decode (Phase 2). With ADR 0002 it's a few ms per call.
- **Capacity:** removes JSON parse + RSC encode from the shared server's CPU for every read.
- **Consistency:** unchanged; fresh per request, no cache.
- **Failure modes:**
  - The token is sent from the browser (it already is, for `validate`).
  - The server-side 401 → `/session-expired` redirect in `fetchFromApi` must be reproduced client-side; it exists for `auth-error` events.
  - CORS is unaffected (same origin via the rewrite).
- **Operational burden, cost:** none.
- **Migration effort:** moderate. `lib/data.ts` and the stores' fetch functions change transport; their callers don't.
- **Reversibility:** high (flag in the fetch layer).

### Option 3 — Fetch read data in React Server Components

Pages become server-rendered with their data, and client stores hydrate from props.

- **Latency:** best possible first paint (HTML arrives with data), and LCP no longer waits for client JavaScript.
- **Capacity:** moves rendering work onto the shared server, which competes with the API and SQL (production runs them on one box).
- **Consistency:** fresh per request, unless Next's caching is enabled. It must stay disabled for workflow data (`dynamic`), per the staleness answers.
- **Failure modes:** the auth model changes (the token lives in `localStorage` and a non-httpOnly cookie today); hydration mismatches.
- **Migration effort:** **high**. Every page is a client component built around Zustand stores and `withAuth`; this is close to a rewrite of the page layer.
- **Reversibility:** low per page once data and markup are restructured.

## Recommendation

Scored against the ranked attributes, best = 3. **Assumes ADR 0002 is adopted.**

| Attribute (rank) | Option 1 — keep | Option 2 — `/api` rewrite for reads | Option 3 — Server Components |
|---|---|---|---|
| 1. Fresh data | 3 | 3 | 2 (only with caching disabled) |
| 2. Latency vs budgets | 3 (predicted within budget with ADR 0002) | 3 (plus 0.1–0.5 s margin) | 3 |
| 3. Simplicity | **3** (no change) | 2 | 0 |
| 4. Cost | 3 | 3 | 2 (server CPU on the shared box) |

**Recommendation: Option 1 for now (keep Server Actions for reads) and re-decide after ADR 0002's first step is measured.**
- With ADR 0002, budgets are predicted to be met through the current path. "Prefer the smallest change that meets the budget" then favours not changing transport.
- **Trigger to adopt Option 2:** if, after ADR 0002 step 1, Admin `/daos` LCP or J1 Admin is still above 2.0 s at p95 (a 20 % margin under budget), or the Server Action hop exceeds 30 % of a journey's critical path. Option 2 is the cheapest remedy and reversible behind a flag.
- **Option 3 is not recommended:** high effort, low reversibility, and it adds rendering CPU to the single production server.
