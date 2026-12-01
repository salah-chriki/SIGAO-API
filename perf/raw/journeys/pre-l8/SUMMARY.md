# Journey baseline — `pre-l8`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 8,238 / 8,495 ms (min 8,206, max 8,495, IQR 111) |
| type-search | 2,038 / 2,097 ms (min 1,993, max 2,097, IQR 5) |
| filter-stage | 544 / 569 ms (min 419, max 569, IQR 31) |
| LCP (hard load) | 8,232 / 8,420 ms (min 8,136, max 8,420, IQR 48) |
| INP (max interaction, whole run) | 720 / 752 ms (min 680, max 752, IQR 56) |
| long tasks (whole run) | 5,330 / 5,444 ms (min 5,220, max 5,444, IQR 103) |
| JS heap at end | 264 / 264 MB (min 263, max 264, IQR 1) |
| data bytes per run | 510 / 10,535 KB (min 35, max 10,535, IQR 10,334) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 8,125 / 8,386 ms (min 8,086, max 8,386, IQR 149) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 83 | 92 | 9 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 93 | 97 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 98 | 104 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 104 | 108 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 108 | 133 | 25 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 129 | 4710 | 4581 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 3308 | 3502 | 194 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3473 | 3479 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4748 | 4792 | 44 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 507.5 KB | 4748 | 8205 | 3457 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 913 / 975 ms (min 884, max 975, IQR 20) |
| type-search | 561 / 576 ms (min 546, max 576, IQR 0) |
| filter-stage | 309 / 334 ms (min 295, max 334, IQR 23) |
| LCP (hard load) | 928 / 992 ms (min 900, max 992, IQR 8) |
| INP (max interaction, whole run) | 80 / 88 ms (min 72, max 88, IQR 16) |
| long tasks (whole run) | 421 / 478 ms (min 374, max 478, IQR 38) |
| JS heap at end | 34 / 35 MB (min 34, max 35, IQR 0) |
| data bytes per run | 82 / 114 KB (min 65, max 114, IQR 49) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 779 / 844 ms (min 760, max 844, IQR 21) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 84 | 92 | 8 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 92 | 96 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 97 | 103 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 103 | 108 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 108 | 115 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 115 | 514 | 399 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 398 | 421 | 23 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 417 | 520 | 103 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 549 | 582 | 33 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 549 | 898 | 349 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 665 / 709 ms (min 616, max 709, IQR 41) |
| type-search | 496 / 504 ms (min 483, max 504, IQR 12) |
| filter-stage | 345 / 377 ms (min 320, max 377, IQR 6) |
| LCP (hard load) | 676 / 732 ms (min 640, max 732, IQR 52) |
| INP (max interaction, whole run) | 56 / 72 ms (min 48, max 72, IQR 0) |
| long tasks (whole run) | 275 / 337 ms (min 256, max 337, IQR 6) |
| JS heap at end | 29 / 29 MB (min 28, max 29, IQR 0) |
| data bytes per run | 545 / 568 KB (min 22, max 568, IQR 514) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 550 / 581 ms (min 509, max 581, IQR 29) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 86 | 95 | 9 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 95 | 99 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 101 | 106 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 106 | 111 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 111 | 118 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 523.3 KB | 118 | 409 | 291 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 316 | 334 | 18 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 333 | 361 | 28 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 435 | 466 | 31 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 19.6 KB | 435 | 664 | 229 |

</details>
