# When does /daos mount? (S3 check, 2026-10-30)

**Probe.** Admin hard-loads `/daos` on the production build, 3 runs (`scratchpad probe-mount.mjs`, Playwright). It records when the page's own loading skeleton appears (text "Supervision des appels d'offres", rendered by `AdminDaosPageSkeleton` as soon as `AdminDaosPage` mounts) against the Server Action requests:

| Run | page mounted | `projects` action sent | `projects` done | `summary` sent |
|---|---:|---:|---:|---:|
| 0 | 4,730 ms | 124 ms | (not captured) | 4,702 ms |
| 1 | 4,325 ms | 112 ms | (not captured) | 4,291 ms |
| 2 | 4,712 ms | 181 ms | 4,654 ms | 4,673 ms |

**In isolation, `withAuth` doesn't wait for the datasets.** `restoreSession` sets `isAuthenticated` before it starts them, and `SIGAO-3/src/hooks/__tests__/withAuth.characterization.test.tsx` shows the page mounting while `projects` is still pending.

**In the browser, the page commits only after the `projects` Server Action has finished.** Next.js runs Server Actions as router transitions, and React holds back the commit of the page's mount until the pending action resolves. That's the most likely mechanism; it's consistent with all three runs and with the unit test.

**So S3 is a consequence of S1 (the Server Action path), not of `withAuth`.** For ADR 0002: removing the large `projects` action from the start-up removes the wait. `withAuth` needs no change.
