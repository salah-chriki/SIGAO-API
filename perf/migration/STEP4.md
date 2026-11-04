# ADR 0002, step 4: the role dashboards without the full project list (`PER_VIEW_DATA`)

**Status:** built and tested locally (API and web unit/integration tests); **not measured, not deployed.** The flag is off by default. Branch `perf/adr-0002-step4` in both repositories, nothing committed or pushed.

## What changed

**API:** `GET /projects/dashboard-projects`.
- **Content:** every project in the user's scope (the list's scope predicate), newest first, with only what the role dashboards, `ProjectCard` and the "Mes tâches" inbox read:
  - `id`, `name`, `stage`, `directionId`, `divisionId`, `initiatorName`;
  - `dao.{title, stage, reference, expectedLaunchDate, estimatedBudget}`, and `dao.lots` / `dao.revisions` as ids only (the web reads their count);
  - `history[].{timestamp, action, stage, actionDate, endDate}`;
  - `markets[].{id, stage, contract.{signedByST, signedByHolder, marketApproved, budgetApproved}}`.
- **Same values as `GET /projects`:** same field names and orders (lots by CreatedAt then Id, markets in lot order, history newest first). A project without a DAO gets `ProjectDto`'s default DAO (stage `ELABORATION`).
- **How:** a few column projections (projects, lots with their market's contract flags, DAO revision ids, history columns) in `ProjectRepository.GetDashboardProjectsAsync`, instead of materialising the graph (bids, users of every history entry, revisions with their users).
- **Why one endpoint for all six roles:** the SM kanban and the ST "en suivi" section show every project in scope, so a per-role filter would only help CE, SB, SOR and TP. One shape keeps one equivalence check.

**Web:**
- **Seam:** `hooks/use-dashboard-projects.tsx`.
  - `DashboardProjectsProvider` (on `/dashboard`) fetches the list once per visit, for the inbox and the dashboard below it.
  - `useDashboardProjects()` returns that list with the flag on, and the store's full list with the flag off (branch by abstraction).
- **Readers:** the six role dashboards (`st-`, `sm-`, `ce-`, `sb-`, `sor-`, `tp-dashboard.tsx`) and `MyTasks` in `role-home.tsx` read through the seam. Their rules are unchanged.
- **Dashboard page:** no longer calls `useProjectsDataset`. With the flag on, no dashboard reads the full list.
- **Login:** with the flag on, `login()` no longer loads the full list for any role. For the role homes it starts the slim request (`lib/dashboard-projects.ts`) before the start-up datasets, and the dashboard picks that request up when it mounts. This keeps the step 1 lesson: loading after the dashboard mounted made SM login 0.73 → 1.28 s.
- **Restore (hard load of `/dashboard`):** the provider fetches on mount; nothing else changes.
- **Flag off:** every path is the old code.
- **Failed load:** the dashboards show empty, as a failed full-list load did.

**Still reading the full list (by design, ADR 0002 option 2 §3):** `/reports`, `/projects-cadres/[id]`, and `/dao/new` (reference generation), each through `useProjectsDataset` on that page only.

## Rules that read data the API doesn't send (unchanged by this step)

These are pre-existing gaps, the same on both paths. They're listed here so the empty widgets aren't mistaken for a step 4 regression.
- **SOR and TP dashboards** filter on `payment.status`.
- **ST "Actions Requises"** reads the legacy `project.contract` (CONTRACTING) and `execution` / `payment`.
- **`ProjectDto`** carries none of these fields, so those widgets are always empty today.
- **The inbox** reads the per-market contracts, so an ST contract to sign shows there but not in the ST dashboard's "Actions Requises". The web tests pin this.

## Equivalence evidence

| Check | Result |
|---|---|
| **API:** `DashboardProjectsTests`. For 9 viewers (Admin, ST, SM, CE, SB, SOR, TP, ST of B, no access rows), `/dashboard-projects` vs `/projects` on the whole shared test database: same ids in the same order, every read field equal, no extra fields. Fixtures add revisions (treated and not), markets with each contract-flag combination, a history `endDate`, and a project out of A's scope | pass |
| API test suite (SQL Server, `SIGAO_DB_CLEANUP_TEST_*`) | 75/75 (74 before + 1) |
| **Web:** `app/dashboard/__tests__/role-home.per-view.test.tsx`. For each role (ST, SM, CE, SB, SOR, TP), the whole rendered home page (inbox + dashboard) from the full store list (flag off) and from the endpoint (flag on) is **identical text**. With the flag on, there is one request shared by inbox and dashboard, and the store is never loaded | 6/6 |
| Same file: fixture checks (each role's cases are on the page, so the comparison isn't vacuous), inbox skeleton until loaded, failed load, Admin/Consultant don't request it, no cache across visits | 10/10 |
| `per-view-startup.test.tsx`: SM `login()` requests no full list, starts one slim request, and the dashboard takes it; Admin requests neither | pass (both `SESSION_BOOTSTRAP` values) |
| Architecture test: the provider, `MyTasks`, the six dashboards and the dashboard page don't touch `useProjectStore`; the seam holds the old path | pass |
| `npm run check:deps` | no violations. `PROJECT_LIST_READERS`: the role dashboards are removed (only the Admin `dashboard.tsx`, which reads the KPI datasets, stays); the seam is added |
| All Vitest | 44/44 files |
| `tsc --noEmit` (web), API build | clean |

## Not done yet (before the canary)

- **Comparison harness on the perf data:**
  - **Run:** `PERF_PASSWORD=... python perf/scripts/compare_dashboard_projects.py migration/step4-dashboard-projects-comparison.md` against an API built from this branch.
  - **Gate:** "identical" for all 8 users; it also records the payload sizes.
  - **Why not run yet:** the perf users share the dev Admin's password, which isn't stored anywhere I can read. The local API on :5010 runs the old binary.
- **Journeys:** J1 SM/ST login → dashboard and a role-dashboard hard load, flag off vs on, alternating order (`step2-j1-order-check.md` lesson).
- **Load:** the k6 bench with a step 4 page mix (`perf/load/k6-stepped.js` needs the role dashboards' new request), plus the CI budget run. The open item this step targets is `GET /projects` p95 268–353 ms at 50 VUs (`../REPORT.md` §1). With this step no measured page calls it, so the per-endpoint budget should close; to be measured.
- **Playwright e2e:** flag off and flag on (`NEXT_PUBLIC_PER_VIEW_DATA=1`).
- **`next build`:** not run here, because another dev server was using this checkout's `.next`.

**Predictions, written before measuring:**
- **Payload:** busiest SM ~9.8 MB → ≤ 1 MB.
- **J1 SM:** unchanged or faster (the login → dashboard settle is ≤ 0.75 s today).
- **API CPU at 50 VUs:** lower than step 3, because the reviewer-role VUs no longer materialise the full graph.
- **`projects`:** drops out of the page mix entirely.

## Rollback

Turn the flag off. There's no data or schema change. The new endpoint is read-only and unused with the flag off.

> **Superseded (2026-11-04):** the old paths and `PER_VIEW_DATA` were removed before any canary (`CLEANUP.md`). Rolling back now means reverting that change.

## Canary

- **Plan:** same as `STEP1.md`.
- **Extra comparison:** role-dashboard time to settled per role, canary vs control.
- **Extra automatic-rollback trigger:** the rate of empty "Mes tâches" inboxes for SM/ST above control + 1 percentage point.
