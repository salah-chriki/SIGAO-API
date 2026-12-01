# When the old paths and `PER_VIEW_DATA` can be deleted

> **Done early (2026-11-04), at the owner's request, without the preconditions below.** None of steps 1–4 had been
> deployed or canaried, and step 4 had not been measured. Removed in both repositories:
> - the old `/daos` page, pending-action input, detail page (and the ST view's list read), role-dashboard path,
>   `updateProject`'s full-list re-read and the full list at session start-up (`login()` and `restoreSession()`,
>   including the `projects` start-up dataset);
> - `PER_VIEW_DATA` itself, `NEXT_PUBLIC_PER_VIEW_DATA` in both pipelines, the flag branches of `k6-stepped.js`
>   (whose mix now includes step 4's `dashboard-projects`; the `projects` ratchet is gone with the endpoint's last
>   measured caller), and the two rollback-rehearsal scripts;
> - the old-path tests (`daos-page.characterization`, `dao-page.characterization`, and the flag-off cases of the
>   ST view, store and start-up tests). The `/daos` filter rules they pinned are covered on the server by the API test
>   `ProjectServiceTests.Summary_filters_and_paging`.
>
> **Rollback is now a revert of that change**, not a flag. Kept: `SESSION_BOOTSTRAP` (ADR 0001), the unpaged
> `GET /projects/summary` (read by `/overview`) and `GET /projects`, still read by `/reports`, `/projects-cadres/[id]`
> and `/dao/new`. The text below is the original plan, kept for the record.

Applies to ADR 0002 steps 1–3 (`STEP1.md`, `STEP2.md`, `STEP3.md`). Until then both paths stay, and the flag-off path stays the tested default of the Playwright suite.

## Preconditions (all of them)

1. **The canary in `STEP1.md` has reached stage 3:** 100 % of users, with the build flag on by default.
2. **It has held there for 20 working days (4 weeks).** That covers at least one month-end, the busiest period for stage transitions. During that time:
   - no automatic rollback fired (the thresholds in `STEP1.md`);
   - no one switched the flag off by hand;
   - real-user `/daos` LCP p75 ≤ 2.5 s and INP p75 ≤ 200 ms for every role;
   - Admin login → dashboard settled ≤ 2.5 s at p75;
   - the `/daos` error-state rate is no higher than before the rollout.
3. **The Perf stage of the pipeline has been green on every nightly run for those 4 weeks** (`azure-pipelines.yml`: contract, API budget, Lighthouse).
4. **No open bug is tagged to the new paths.**

If a precondition fails, the clock restarts after the fix ships.

## What is deleted

Do it in one PR per step, with step 1 first. Each PR passes the full gate (Vitest, Playwright, API build, Checks stage), and its description links the 4 weeks of canary metrics.

**Step 1 (`/daos`):**
- `AdminDaosPage` and its helpers in `SIGAO-3/src/app/daos/page.tsx`; `DaosPage` renders `ServerPagedDaosPage` directly.
- `daos-page.characterization.test.tsx`: it pins the client-side rules of the old page. Those rules now live on the server.
  - Before deleting the test, port its cases to an API test of `GET /projects/summary?…`, or keep `perf/scripts/compare_summary_paged.py` in the Perf stage as their guard.
- **Goes away with the old path:** the latent `projectMasterId: null` quirk (`../contract/README.md`). One project without a master puts the whole old page into its error state.
- `restoreSession`'s flag branch in `stores/auth-store.ts`. The flag-on behaviour (no project list at start-up) becomes the only one, and `useProjectsDataset` loses its flag check.
- **Kept:** the unpaged `GET /projects/summary`. `/overview` (`process-overview.tsx`) still reads it, and it's part of the 152-response contract.

**Step 2 (Admin dashboard):**
- The `useProjectStore().projects` branch of `usePendingActionInput` in `pending-actions-widget.tsx`. The widget reads `/projects/pending-action-projects` only.
- The widget's old-path characterization test becomes its only test, run on the new input (`pending-actions-widget.per-view.test.tsx` already does this).

**Step 3 (detail page):**
- `ListDaoDetailsPage` in `SIGAO-3/src/app/dao/[id]/page.tsx`; `DaoDetailsPage` renders `PerViewDaoDetailsPage` directly.
- The flag branch of `updateProject` in `stores/project-store.ts`: re-reading the saved project becomes its only behaviour there. `addProject` and `addProjectWithDocuments` on `/dao/new` still re-fetch the list.
- The ST view's flag check: it uses the `project` prop.
- `dao-page.characterization.test.tsx` goes. `dao-page.per-view.test.tsx` already pins the same expectations on the new path.
- The unused `allProjects` in the SM and CE views, and the dead `generateReference`, can go in the same PR. They're unused on both paths.
- **Kept:** `GET /projects/{id}` (unchanged, other callers) and `GET /projects/{id}/full`.

**Then the flag itself:**
- `PER_VIEW_DATA` in `lib/feature-flags.ts`.
- `NEXT_PUBLIC_PER_VIEW_DATA` in both pipelines.
- The `PER_VIEW_DATA` branches of `perf/load/k6-stepped.js`: the flag-on page mix becomes the only one.
- Keep `SESSION_BOOTSTRAP` (ADR 0001); it is a separate decision.

## Fitness functions to tighten in the same PRs

- `SIGAO-3/.dependency-cruiser.cjs`: remove `src/app/daos/page.tsx` and `src/components/admin/dashboard/pending-actions-widget.tsx` from `PROJECT_LIST_READERS`. They no longer import the store, so the rule then forbids any return.
- `src/test/architecture/per-view-data.arch.test.ts`: the "detector check" cases that point at the deleted old code go with it (step 4 is done, so no role dashboard is left to point them at).
- `perf/scripts/check_api_layers.py`: no change.
- `perf/contract/reference-index.json`: stays valid. The API's existing endpoints don't change when the web's old paths go. Re-take it only if an endpoint is deliberately changed or removed.

## Not part of this cleanup

`GET /projects` (the full aggregate) is still read by `/reports`, `/projects-cadres/[id]` and `/dao/new`, which ADR 0002 keeps on it. With the flag on, no dashboard and no `login()` reads it since step 4 (`STEP4.md`).

**Step 4 (role dashboards)**, once it has had its own 4 weeks:
- The flag-off branch of `useDashboardProjects` in `hooks/use-dashboard-projects.tsx`: the role homes read `/projects/dashboard-projects` only.
- `role-home.per-view.test.tsx` keeps its fixture checks, run on the new path only.
- `src/hooks/use-dashboard-projects\.tsx` leaves `PROJECT_LIST_READERS`.
