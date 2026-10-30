# Re-diagnosis after Phase 3 (local fixes)

**Fixes kept** (details in `../fixes/LOG.md`):
- L3, plus its refinement: narrow root query.
- L1: id-only access checks.
- L2: summary projection.
- L8: deferred `/daos` filters.

**Reverted:** L5. **Not applied:** L4, L6, L7.

**Measured as in Phase 1:**
- journeys with the tracing API, 5 runs (`journeys-baseline-vs-phase3.md`);
- the stepped load test (`../raw/load/after-phase3/SUMMARY.md`).

## Budget status

| Journey / metric | Baseline (median / p95) | After Phase 3 | Budget | Status |
|---|---|---|---|---|
| API p95 at 50 VUs | 403 ms (stepped) · 371 ms (bench, 3 runs) | **120 ms** (stepped) · 120 ms (bench, 2 runs) | 300 ms | ✅ met |
| API p95 at 100 VUs | 2,312 ms | **261 ms** | (2× target load) | ✅ |
| Peak throughput | 123 req/s at 50 VUs, *falling* after | **260 req/s at 100 VUs, still rising** | — | knee moved past 100 VUs |
| J1–J4, SM and ST | within budget | improved beyond noise everywhere (e.g. SM `/daos` LCP 1,180 → 752 ms, INP 56 → 32 ms; DAO detail 986 → 775 ms) | | ✅ |
| **J2 `/daos` Admin, LCP** | 8,736 / 9,048 ms | **6,828 / 8,676 ms** (bimodal, ranges overlap: ≈) | 2,500 ms | ❌ |
| **J2 `/daos` Admin, INP** | 560 / 624 ms | 552 / 744 ms (≈) | 200 ms | ❌ |
| **J1 login → dashboard, Admin** | 5,534 / 5,683 ms | 4,835 / 5,345 ms (≈) | 2,500 ms if confirmed | ❌ (budget to confirm) |

**Load-test caveats:**
- **Knee rule.** The stepped test flags 50 VUs only because the 1-VU p95 dropped to 59 ms, so 120 ms counts as "doubled". Throughput grows in proportion to VUs all the way to 100.
- **New limit.** CPU on the shared machine: 94 % at 100 VUs, with the API at ~6 cores and SQL at ~3.
- **Seeding.** The baseline stepped run was unseeded and this one is seeded. The per-step differences (e.g. 2,312 → 261 ms at 100 VUs) are far larger than the unseeded spread.

## What is left, per hop (Admin `/daos`, 5 runs)

| Hop | Baseline | Now | Why it didn't move |
|---|---:|---:|---|
| `projects` Server Action (bootstrap) | ~4.3 s | **3.9–4.9 s** (bimodal) | Admin `/projects` still returns the whole graph by design: 121 MB, API p95 2.47 s. Then the Next hop (parse + RSC encode) and client decode |
| `summary` starts after the bootstrap finishes | 4.1–4.4 s | 4.0–5.0 s | the page commits only after the `projects` Server Action finishes (S3, a consequence of S1; see `s3-mount-probe.md`) |
| `summary` Server Action | ~4.3 s | **2.6 s** | the API now serves it in **≤ 0.19 s** (was 1.7–1.9 s). The other ~2.4 s is the Next hop plus a main thread busy decoding the `projects` stream and rendering 5,000 rows |
| Render / layout of 5,000 rows | ~2.8 s (overlapping) | similar | client-side rendering of everything (S2) |
| INP per keystroke | 0.2–1.0 s | first key ~0.19 s, later keys 0.5–0.8 s | the deferred 5,000-row commit blocks the next key (L8 notes) |

**Bimodality.** The `projects` hop takes either ~3.8–4.0 s or ~4.8–5.0 s per run, on every build measured. It appears with both the bench and the tracing API, so the cause is most likely the Next.js server process rather than SQL or EF (my guess: a major GC while handling a 121 MB string and its RSC encoding). Not investigated further: it disappears if that payload stops crossing the hop, which is what S1/S2 address.

## Classification now

| ID | Cost | Class | Status |
|---|---|---|---|
| L1, L2, L3 | full-graph loads where ids or summaries were enough; memory-grant queueing | LOCAL | **fixed** |
| L8 | `/daos` input waits on the table render | LOCAL | partly fixed (SM/ST); Admin needs fewer DOM rows |
| L8b (new) | virtualise the `/daos` table (it already sits in a fixed-height scroll area) | LOCAL, **declined**: handle in ADR 0002 | adds a dependency (e.g. `@tanstack/react-virtual`) and changes the DOM: off-screen rows aren't in the page, which affects find-in-page and row-counting tests. Would likely bring Admin INP under 200 ms on its own |
| **S1** | data path through Next.js Server Actions: queued one at a time, parsed and re-encoded as RSC in Node, decoded on the client main thread | STRUCTURAL | **open → ADR** |
| **S2** | every page loads the user's whole project aggregate into a global store; views are derived client-side (Admin: 5,000 projects, 121 MB) | STRUCTURAL | **open → ADR** (the main cause of the remaining Admin time) |
| **S3** | page-specific data waits for the global bootstrap | STRUCTURAL: **a consequence of S1, not `withAuth`** | corrected in Phase 5: `withAuth` renders after `validate`, but the browser commits the page only after the in-flight `projects` Server Action finishes (`s3-mount-probe.md`). Resolved by ADR 0002 taking `projects` out of the start-up |
| S4 | CPU / SQL memory contention on one box | environmental, **matches production** (one server, SQL Express) | not binding at the target load (60 % machine CPU at 50 VUs, SQL grants fixed by L3); the ADRs must not add load that competes on the same box |
| `my-notifications/unread` | 585 MB response; not used by the UI | LOCAL | **approved: fix** (return `NotificationDto`s) |

## Proposed Phase 4 ADRs

Only for what is still over budget, which is the Admin journeys:

1. **ADR 0002: per-view data instead of the global project store (S2 + S3).** Options:
   - keep the current architecture;
   - add paged/filtered list and detail-by-id endpoints that views fetch for themselves, with the store holding only what the current view needs;
   - the same, behind the existing store interface (branch by abstraction), so components don't change at first.
2. **ADR 0003: the read path through Next.js Server Actions (S1).** Options:
   - keep Server Actions;
   - send reads through the existing `/api` rewrite, which streams bytes without re-encoding;
   - fetch read data in Server Components.

   Its value depends on ADR 0002: once payloads are small, S1's cost shrinks to the queued round-trips (~0.1–0.5 s per the `SESSION_BOOTSTRAP` measurement).

In both ADRs, any caching option is constrained by your ranking (fresh data > latency) and by the staleness question, which is still open.
