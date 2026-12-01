# ADR 0002, step 2: Admin dashboard without the full project list (`PER_VIEW_DATA`)

**Status:** built and verified locally; **not deployed.** The flag is off by default.

## What changed

**API:**
- `GET /projects/pending-action-projects` returns the projects in a stage that can produce a pending action (VALIDATION_SM / CE / ESTIMATION_SB, CONTRACTING, RECEPTION, LIQUIDATION), newest first.
- It carries only what the pending-actions widget reads: `id`, `name`, `stage`, `directionId`, and `markets[]` with `stage` and `contract.{signedByST, budgetApproved}`.

**Web:**
- **Widget input:** the Admin dashboard's pending-actions widget takes its input from that endpoint when the flag is on, and from `useProjectStore().projects` when it's off. Its rules are unchanged (branch by abstraction).
- **Dashboard page:** it loads the full list only for roles whose dashboard reads it (`lib/per-view-data.ts`): every role except Admin and Consultant.
- **Login:** `login()` skips the full list for Admin and Consultant when the flag is on.

## Why the rules could stay untouched

- **Input fields.** The widget reads `stage`, `name`, `directionId`, the markets' stage and contract flags, and `execution` / `payment`.
- **What the API sends.** `ProjectDto.stage` is the DAO stage, which never goes past CONTRACTING, and the DTO carries neither `execution` nor `payment`. So only the first four stages produce actions today, and the RECEPTION / LIQUIDATION branches are unreachable.
- **Contract flags are real values.** `Market.Contract` is an owned type, auto-loaded with the market.

## Equivalence evidence

| Check | Result |
|---|---|
| Widget characterization, old path: 15 fixture projects covering every rule, including the unreachable branches, order, direction abbreviation, links, empty state (Phase 5, mutation-checked) | pass |
| Same fixtures and expected actions through the new endpoint (flag on), with the full store left empty | pass |
| Comparison harness `step2-pending-actions-comparison.md`: new endpoint vs `/projects` filtered and projected, 8 users | **identical** for all 8. Admin: 3,772 projects, 6,680 markets |
| API contract (152 responses) | 152/152 |
| Browser rollback rehearsal, Admin hard load (`step2-rollback-browser.md`) | the full list is not requested with the flag on. **The same 1,152 actions in the same order** off → on → off |
| Vitest | 82/82 |
| Playwright (flag off) | 5 pass; `full-journey` fails at the known stale step |

## Measured

**Browser** (`step2-journeys-off-vs-on.md`; one build, median / p95, 5 runs):

| Journey | Flag off | Flag on | Budget |
|---|---|---|---|
| **J1 Admin login → dashboard** | 4,467 / 4,786 ms | **1,136 / 1,608 ms** | ✅ 2,500 (was ❌) |
| J2 Admin `/daos` LCP / INP | 6,100 ms / 472 ms | 412 ms / 120 ms | ✅ (step 1) |
| J1 SM, ST | 725 / 598 ms | ≈ (744 / 607 ms) | ✅ |

**SM/ST ordering effect.** The first comparison showed SM/ST login 160–256 ms slower with the flag on. Their request sequence is identical, but every call was uniformly slower, including the plain `/api/auth/login`, because the flag-on run always went second against a warmed API. With the order reversed (flag on first), they are unchanged (`step2-j1-order-check.md`). **Lesson:** alternate the order when comparing paths.

**ADR prediction for J1 Admin:** 0.9–1.2 s. **Measured:** 1.14 s median, 1.61 s p95.

**API under load** (50 VUs, k6 models the Admin dashboard too, 2 runs):

| | p95 | API CPU | req/s |
|---|---|---|---|
| Step 1 | 68 / 65 ms | 2.45 cores | 152 |
| Step 2 | **62 / 59 ms** | **2.10 cores (−14 %)** | 155 |

**Prediction written before measuring:** CPU −5 to −15 % (✅ −14 %), p95 unchanged within noise (measured 3–6 ms lower, ranges not overlapping). At 50 VUs only one VU is Admin; each of its dashboard views now skips a ~2 s, 121 MB → 2.2 MB call.

## Payload

| User | `/projects` | `/projects/pending-action-projects` |
|---|---:|---:|
| Admin | 121.3 MB | 2.2 MB |
| busiest SM | 9.8 MB | 175 KB |

## Rollback

Turn the flag off (rehearsed). There's no data or schema change.

> **Superseded (2026-11-04):** the old paths and `PER_VIEW_DATA` were removed before any canary (`CLEANUP.md`). Rolling back now means reverting that change.

## Canary

Same plan as step 1 (`STEP1.md`), with one extra comparison: Admin dashboard time to settled, canary vs control.
