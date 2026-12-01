# Journey baseline — `l8`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 8,263 / 8,694 ms (min 7,500, max 8,694, IQR 97) |
| type-search | 1,997 / 2,113 ms (min 1,692, max 2,113, IQR 34) |
| filter-stage | 588 / 610 ms (min 485, max 610, IQR 56) |
| LCP (hard load) | 8,256 / 8,680 ms (min 7,484, max 8,680, IQR 164) |
| INP (max interaction, whole run) | 752 / 832 ms (min 616, max 832, IQR 120) |
| long tasks (whole run) | 6,004 / 6,347 ms (min 4,707, max 6,347, IQR 89) |
| JS heap at end | 326 / 327 MB (min 324, max 327, IQR 2) |
| data bytes per run | 510 / 10,535 KB (min 1, max 10,535, IQR 10,026) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 8,155 / 8,575 ms (min 7,396, max 8,575, IQR 133) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 86 | 98 | 12 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 98 | 102 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 104 | 109 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.0 KB | 109 | 115 | 6 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 114 | 140 | 26 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 135 | 4969 | 4834 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 3514 | 3693 | 179 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3665 | 3672 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4995 | 5023 | 28 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 4995 | 8325 | 3330 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 913 / 936 ms (min 793, max 936, IQR 8) |
| type-search | 453 / 461 ms (min 447, max 461, IQR 8) |
| filter-stage | 315 / 326 ms (min 303, max 326, IQR 12) |
| LCP (hard load) | 924 / 936 ms (min 792, max 936, IQR 4) |
| INP (max interaction, whole run) | 32 / 40 ms (min 24, max 40, IQR 0) |
| long tasks (whole run) | 341 / 400 ms (min 321, max 400, IQR 32) |
| JS heap at end | 38 / 38 MB (min 38, max 38, IQR 0) |
| data bytes per run | 114 / 114 KB (min 65, max 114, IQR 49) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 798 / 806 ms (min 684, max 806, IQR 6) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 76 | 85 | 9 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 86 | 89 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 91 | 97 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 97 | 102 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 102 | 110 | 8 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 110 | 510 | 400 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 392 | 415 | 23 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 410 | 515 | 105 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 540 | 571 | 31 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 540 | 911 | 371 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 664 / 754 ms (min 628, max 754, IQR 12) |
| type-search | 438 / 446 ms (min 413, max 446, IQR 5) |
| filter-stage | 334 / 362 ms (min 308, max 362, IQR 8) |
| LCP (hard load) | 680 / 764 ms (min 640, max 764, IQR 8) |
| INP (max interaction, whole run) | 48 / 56 ms (min 48, max 56, IQR 8) |
| long tasks (whole run) | 280 / 289 ms (min 248, max 289, IQR 5) |
| JS heap at end | 29 / 29 MB (min 28, max 29, IQR 1) |
| data bytes per run | 44 / 545 KB (min 12, max 545, IQR 13) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 552 / 605 ms (min 523, max 605, IQR 13) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 90 | 99 | 9 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 99 | 103 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 105 | 110 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 110 | 115 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 115 | 122 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 122 | 395 | 273 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 312 | 330 | 18 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 328 | 351 | 23 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 420 | 451 | 31 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 19.6 KB | 420 | 663 | 243 |

</details>
