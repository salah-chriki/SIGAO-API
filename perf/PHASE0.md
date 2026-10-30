# Phase 0 — Targets and constraints

Status: **draft, awaiting confirmation** (2026-10-30)

## Critical journeys

| # | Journey | What is measured |
|---|---|---|
| J1 | Login → role dashboard | Login POST through to the dashboard being interactive (KPIs, pending actions, notifications) |
| J2 | DAO list `/daos` | First load with the full list, plus search and filter interactions |
| J3 | DAO detail `/dao/[id]` | Opening a DAO, plus a stage-transition action |
| J4 | Documents | Upload, and download (200 KB / 1 MB / 4 MB) |

Every journey is measured for each relevant role, always including Admin (sees everything) and the busiest SM (most data in scope).

## Budgets

| Metric | Budget | Measured how |
|---|---|---|
| LCP | ≤ 2.5 s | Lighthouse / Chrome trace, production build (`next build && next start`), no throttling unless agreed |
| INP | ≤ 200 ms | Scripted interactions: search typing, filter change, stage action |
| API p95 | ≤ 300 ms | k6 at **50 concurrent users**, per endpoint on each journey's critical path |
| Document download | **proposed**: time-to-first-byte inside the 300 ms API budget | Transfer time depends on file size, so only TTFB is budgeted |

Each figure is the median and p95 over repeated runs, with spread. A change counts as a gain only if it exceeds the run-to-run noise.

## Data

- Dataset: `SIGAO_DB_PERF` (see `datagen/README.md`): **5,000 projects and 400 users**, a 12-month projection.
- Environment: local machine, SQL Server 2025 **Express** (4-core / ~1.4 GB buffer-pool cap) and the .NET 10 runtime rolled forward from net9.0. Before/after comparisons are valid on this setup; absolute numbers will differ from production.

## Ranked quality attributes

1. **Correctness of fresh data.** A stale approval or stage state is worse than a slow page. Any cache needs exact invalidation or must be scoped to data that can't go stale.
2. **Latency**
3. **Simplicity**
4. **Cost**

## Assumed constraints (to confirm)

- **Infrastructure:** no new infrastructure to operate (no Redis, no message queue, no CDN change). Only in-process cache and the existing SQL Server.
- **Team:** small. Changes must stay readable for the existing team.
- **Earlier work:** the perf commits already on `perf/optimization` in both repos count as part of the baseline. ADR 0001, the batched session bootstrap behind `SESSION_BOOTSTRAP` (off by default), will be measured both flag-off and flag-on.

## Addendum: answers after Phase 3 (2026-10-30)

- **J1 login → dashboard settled:** held to **2.5 s**, like LCP.
- **Production** runs on **one server with SQL Server Express** (API, Next.js and SQL Server together), like this test machine. So the shared-CPU contention and Express's ~1.4 GB memory cap (S4) are real in production, and absolute numbers here are closer to production than first assumed. Hardware size still differs.
- **Staleness tolerances:**

  | Data | May be stale for |
  |---|---|
  | Workflow stage and approvals | never (always fresh) |
  | Permissions and scope | until the next request |
  | Dashboards (KPIs, summary, recent history) | 30–60 s |
  | Notifications | a few seconds |
  | Directions and divisions | minutes |

- **`/notifications/my-notifications/unread`:** fix it. Return the same DTOs as `my-notifications`; the response shape changes, but the UI doesn't use it.
- **Virtualising the Admin `/daos` table:** not as a local fix. Admin INP is handled in ADR 0002 (server-side filtering and paging).
