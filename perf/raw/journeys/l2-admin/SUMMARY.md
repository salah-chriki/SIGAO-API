# Journey baseline — `l2-admin`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 319 / 326 ms (min 304, max 326, IQR 8) |
| submit-to-dashboard | 5,131 / 5,793 ms (min 4,691, max 5,793, IQR 871) |
| LCP (hard load) | 404 / 416 ms (min 388, max 416, IQR 16) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 611 / 770 ms (min 546, max 770, IQR 168) |
| JS heap at end | 275 / 277 MB (min 265, max 277, IQR 7) |
| data bytes per run | 4 / 10,060 KB (min 4, max 10,060, IQR 10,024) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,722 / 5,350 ms (min 4,299, max 5,350, IQR 904) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 49 | 237 | 188 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 240 | 249 | 9 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 351 | 358 | 7 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 358 | 364 | 6 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 364 | 388 | 24 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 9.8 MB | 384 | 4642 | 4258 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 3455 | 3638 | 183 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3613 | 3621 | 8 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 4658 | 4721 | 63 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4707 | 4874 | 167 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 8,656 / 8,864 ms (min 6,715, max 8,864, IQR 1,815) |
| type-search | 2,158 / 2,290 ms (min 1,758, max 2,290, IQR 93) |
| filter-stage | 516 / 545 ms (min 499, max 545, IQR 28) |
| LCP (hard load) | 8,636 / 8,764 ms (min 6,716, max 8,764, IQR 1,800) |
| INP (max interaction, whole run) | 808 / 848 ms (min 608, max 848, IQR 80) |
| long tasks (whole run) | 5,678 / 5,951 ms (min 4,470, max 5,951, IQR 1,209) |
| JS heap at end | 250 / 265 MB (min 250, max 265, IQR 14) |
| data bytes per run | 10,226 / 10,734 KB (min 3, max 10,734, IQR 10,366) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 8,547 / 8,757 ms (min 6,652, max 8,757, IQR 1,769) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 88 | 99 | 11 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 100 | 104 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 106 | 112 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 112 | 118 | 6 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 118 | 146 | 28 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 140 | 4961 | 4821 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 198.7 KB | 3574 | 3800 | 226 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3766 | 3773 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4984 | 5019 | 35 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 4984 | 8655 | 3671 |

</details>
