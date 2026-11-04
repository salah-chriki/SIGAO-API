# ADR 0002, step 3: the detail page without the full project list (`PER_VIEW_DATA`)

**Status:** built and verified locally; **not deployed.** The flag is off by default.

## Why now

The Phase 7 Lighthouse check measured `/dao/[id]` for Admin, which J3 never covered (Phase 0 defined it for the SM only).
- **Measured:** LCP **5.5–6.7 s**, over the 2.5 s budget. The page loaded all 5,000 projects (121 MB) to show one.
- **Decision:** you approved building step 3 on 2026-10-31.

## What changed

**API:** `GET /projects/{id}/full`.
- **Same output as the list:** the `ProjectDto` this user gets as that project's element of `GET /projects`.
- **Same code path:** the list's scope predicate, its reference, lot and history loads (`ProjectRepository.GetInListScopeAsync`), and its revision-and-mapping step. `ProjectService.ToDtosWithRevisionsAsync` is now shared by both.
- **Status codes:** 403 when the project exists but is outside the user's scope; 404 when it doesn't exist.
- **Why not the existing `GET /projects/{id}`:** it loads and maps differently, and its output doesn't equal the list's element (`dao.commissionTransmission` null, `dao.description` empty, checked on the contract snapshots). It is unchanged.

**Web:**
- **Detail page, flag on:** `/dao/[id]` fetches only its project, through `lib/project-detail.ts`. That server action returns 403/404 as values, because a production build strips the message from errors thrown by a server action.
- **Store:** the project is held in a `detail` slot keyed by id. A late answer for a project the user has already left is ignored.
- **Mutations:** with the flag on, `updateProject` re-reads the saved project instead of the whole list.
  - Every other dataset is marked stale and re-fetched by the next page that reads it, the full list included.
  - If the list is in memory, its copy of the project is replaced with the fresh one.
- **ST view:** uses the project the page passes in. A list copy can be older than the one the page just fetched.
- **Flag off:** every path is the old code (`ListDaoDetailsPage`).

**Not needed by the role views:**
- the SM view's `allProjects` feeds only `generateReference`, which is never called (dead code);
- the CE view destructures `allProjects` and doesn't use it.

## Equivalence evidence

| Check | Result |
|---|---|
| Old path, web: detail-page characterization tests, written before the change and mutation-checked (removing the post-mutation re-fetch fails one) | 12/12 pass |
| New path, web: the same expectations on the flag-on path, plus 403, error and retry, the late-answer guard, and the list copy kept fresh | 15/15 pass |
| Architecture test: `PerViewDaoDetailsPage` (and the content it renders) reads no project list; the old page does | pass |
| **API comparison harness** (`step3-project-full-comparison.md`): `/full` vs the `/projects` element for **every project in each of 8 users' lists**: Admin 5,003, the others 260–689 each | **7,850/7,850 identical**; out-of-scope ids 25/25 → 403 (×7 users); unknown id → 404 |
| API contract: 152 responses, plus the step 1–2 harnesses, on the new API (`step3-contract.txt`) | 152/152, no differences |
| Browser, flag on: SM transmits to CE 6× on the real views | all 6 DAOs at `VALIDATION_CE` with reference `07/2026` in the DB; no request for the full list |
| All Vitest | 117/117 |
| Playwright e2e, flag off **and** flag on (`NEXT_PUBLIC_PER_VIEW_DATA=1` dev server) | 5 pass in both; `full-journey` fails at the known "SM signs the DAO" step and nowhere earlier. With the flag on, its ST → SM handoffs before that step go through the new detail page |
| Dependency rules | no new cycle. The first version closed one, `project-store → lib/project-detail → lib/types → … → project-store`, which the Phase 7 rule caught; the server action is now generic instead of importing `Project` |

**One intended difference** (documented in ADR 0002):
- **Before:** an out-of-scope id showed "Appel d'offres … non trouvé".
- **Now:** it shows "Accès refusé" (403). An unknown id still shows "non trouvé".

## Measured

**Browser J3**: `step3-journeys-off-vs-on.md`, with a second flag-on run measured after flag off in `step3-journeys-off-vs-on-second.md`.
- One build (`NEXT_PUBLIC_PER_VIEW_DATA=1`, the flag switched per browser); 5 runs each.
- The DB was rebuilt and the API restarted before each run.
- J3 now also covers Admin: the hard load only, nothing changed.

| J3 metric | Flag off | Flag on (1st) | Flag on (2nd) | Budget |
|---|---:|---:|---:|---|
| **Admin: load detail** | 4,558 / 5,110 | **550 / 673** | **554 / 626** | — |
| **Admin: LCP** | 4,292 / 4,848 | **272 / 396** | **276 / 344** | 2,500 ✅ (was ❌) |
| SM: load detail | 774 / 822 | **537 / 590** | **532 / 576** | — |
| SM: LCP | 508 / 564 | 256 / 312 | 248 / 300 | ✅ |
| SM: consult 3 documents | 2,974 / 3,278 | 2,969 / 3,153 | 3,045 / 3,227 | ≈ |
| SM: transmit to CE | 688 / 767 | **337 / 379** | **367 / 405** | — (no full-list re-fetch after the save) |
| INP (Admin, SM) | 0 · 24 / 40 | 0 · 24 / 32 | 0 · 24 / 32 | ✅ |

**Lighthouse** (`../raw/fitness/lighthouse-step3.md`, fresh DB, median of 3):
- **Admin `/dao/[id]`: 596 ms** (was 5,542–6,152 ms).
- SM `/dao/[id]`: 414 ms.
- Every other page: 443–624 ms.

**ADR 0002's prediction for J3 SM:** ≈ 500–650 ms. **Measured:** 537 / 590 ms ✅. The ADR made no prediction for Admin or for CPU in this step, and none was written before measuring. The numbers below are measurements only.

**API under load** (bench, 50 VUs; alternating order, each run on a fresh DB and a fresh API; `PER_VIEW_STEPS=2` is the step 2 page mix on the same code):

| Run | p95 | API CPU | alloc | req/s |
|---|---:|---:|---:|---:|
| step 2 mix (1) | 55 ms | 2.14 cores | 431 MB/s | 155.7 |
| **step 3 mix (1)** | **31 ms** | **1.21 cores** | 264 MB/s | 156.1 |
| **step 3 mix (2)** | **28 ms** | **1.07 cores** | 245 MB/s | 157.5 |
| step 2 mix (2) | 57 ms | 2.20 cores | 445 MB/s | 154.8 |

- **Overall:** −48 % API CPU and p95 halved; the ranges don't overlap.
- **`project-full` p95:** 9–11 ms.
- **`projects` p95:** 302–353 ms, still over 300 ms. The role dashboards and non-Admin `login()` still load the full list (step 4).
- **CI budget check:** PASS with the step 3 mix (`../raw/load/ci-budget-step3`): overall 25 ms, `project-full` 7 ms, `projects` 268 ms.

## Payload

| User | `/projects` (old detail page) | `/projects/{id}/full`, largest in scope |
|---|---:|---:|
| Admin | 121.3 MB | 134 KB |
| busiest SB/TP | 16.3 MB | 123 KB |

## Rollback

- **How:** turn the flag off. There's no data or schema change.
- **Rehearsed:** the flag-off runs above are the same build with the flag switched off in the browser. Every repetition used the full list again, as before, and all J3 steps completed.

> **Superseded (2026-11-04):** the old paths and `PER_VIEW_DATA` were removed before any canary (`CLEANUP.md`). Rolling back now means reverting that change.

## Canary

- **Plan:** same as `STEP1.md`.
- **Extra comparison:** `/dao/[id]` LCP per role, canary vs control.
- **Extra automatic-rollback trigger:** the `/dao/[id]` "Accès refusé" rate above control + 1 percentage point. That would mean the new scope check disagrees with the old list somewhere.
