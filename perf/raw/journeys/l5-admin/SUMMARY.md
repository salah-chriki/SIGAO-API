# Journey baseline — `l5-admin`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 330 / 428 ms (min 320, max 428, IQR 55) |
| submit-to-dashboard | 4,922 / 5,903 ms (min 4,687, max 5,903, IQR 992) |
| LCP (hard load) | 420 / 476 ms (min 400, max 476, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 580 / 790 ms (min 559, max 790, IQR 163) |
| JS heap at end | 276 / 276 MB (min 268, max 276, IQR 6) |
| data bytes per run | 202 / 367 KB (min 2, max 367, IQR 198) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,510 / 5,470 ms (min 4,270, max 5,470, IQR 971) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 52 | 276 | 224 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 278 | 286 | 8 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 397 | 403 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.0 KB | 403 | 409 | 6 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 408 | 435 | 27 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 429 | 4417 | 3988 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 3283 | 3481 | 198 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3457 | 3463 | 6 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 4434 | 4512 | 78 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4497 | 4670 | 173 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 6,861 / 6,911 ms (min 6,492, max 6,911, IQR 307) |
| type-search | 1,706 / 1,851 ms (min 1,623, max 1,851, IQR 75) |
| filter-stage | 475 / 483 ms (min 453, max 483, IQR 24) |
| LCP (hard load) | 6,864 / 6,904 ms (min 6,500, max 6,904, IQR 308) |
| INP (max interaction, whole run) | 544 / 656 ms (min 520, max 656, IQR 56) |
| long tasks (whole run) | 4,169 / 4,743 ms (min 4,062, max 4,743, IQR 50) |
| JS heap at end | 258 / 264 MB (min 257, max 264, IQR 7) |
| data bytes per run | 510 / 10,734 KB (min 510, max 10,734, IQR 10,223) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 6,772 / 6,817 ms (min 6,405, max 6,817, IQR 288) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 70 | 77 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 79 | 82 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 83 | 89 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 89 | 94 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 94 | 118 | 24 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 113 | 4162 | 4049 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 3013 | 3174 | 161 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3150 | 3156 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4200 | 4244 | 44 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 507.5 KB | 4200 | 6896 | 2696 |

</details>
