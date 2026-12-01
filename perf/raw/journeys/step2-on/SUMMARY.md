# Journey baseline — `step2-on`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 312 / 491 ms (min 300, max 491, IQR 35) |
| submit-to-dashboard | 1,136 / 1,608 ms (min 1,059, max 1,608, IQR 423) |
| LCP (hard load) | 400 / 544 ms (min 392, max 544, IQR 12) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 84 / 185 ms (min 67, max 185, IQR 42) |
| JS heap at end | 21 / 25 MB (min 21, max 25, IQR 1) |
| data bytes per run | 267 / 267 KB (min 1, max 267, IQR 2) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 676 / 1,117 ms (min 608, max 1,117, IQR 407) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 45 | 227 | 182 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 229 | 235 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 340 | 346 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 346 | 350 | 4 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 350 | 377 | 27 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 368 | 492 | 124 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 456 | 462 | 6 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 503 | 562 | 59 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 548 | 705 | 157 |
| submit-to-dashboard | → | `POST action:projects/pending-action-projects @/dashboard` | 200 | 262.9 KB | 1024 | 1135 | 111 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 338 / 382 ms (min 327, max 382, IQR 16) |
| submit-to-dashboard | 942 / 1,014 ms (min 867, max 1,014, IQR 69) |
| LCP (hard load) | 428 / 448 ms (min 412, max 448, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 828 / 935 ms (min 800, max 935, IQR 49) |
| JS heap at end | 32 / 32 MB (min 31, max 32, IQR 1) |
| data bytes per run | 82 / 82 KB (min 65, max 82, IQR 17) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 764 / 823 ms (min 674, max 823, IQR 65) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 47 | 267 | 220 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 270 | 282 | 12 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 386 | 393 | 7 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 393 | 400 | 7 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 400 | 411 | 11 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 411 | 918 | 507 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 16.5 KB | 790 | 816 | 26 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 813 | 923 | 110 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 326 / 384 ms (min 326, max 384, IQR 9) |
| submit-to-dashboard | 742 / 746 ms (min 704, max 746, IQR 35) |
| LCP (hard load) | 428 / 436 ms (min 412, max 436, IQR 8) |
| INP (max interaction, whole run) | 16 / 16 ms (min 16, max 16, IQR 0) |
| long tasks (whole run) | 296 / 350 ms (min 270, max 350, IQR 27) |
| JS heap at end | 21 / 22 MB (min 21, max 22, IQR 1) |
| data bytes per run | 35 / 548 KB (min 25, max 548, IQR 523) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 548 / 565 ms (min 533, max 565, IQR 19) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 55 | 281 | 226 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 283 | 290 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 396 | 402 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 402 | 409 | 7 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 409 | 418 | 9 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 418 | 728 | 310 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 9.7 KB | 636 | 651 | 15 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 651 | 684 | 33 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 442 / 483 ms (min 409, max 483, IQR 20) |
| type-search | 665 / 676 ms (min 651, max 676, IQR 12) |
| filter-stage | 448 / 524 ms (min 442, max 524, IQR 51) |
| LCP (hard load) | 412 / 476 ms (min 384, max 476, IQR 32) |
| INP (max interaction, whole run) | 120 / 120 ms (min 104, max 120, IQR 0) |
| long tasks (whole run) | 894 / 974 ms (min 842, max 974, IQR 32) |
| JS heap at end | 152 / 153 MB (min 147, max 153, IQR 4) |
| data bytes per run | 14 / 66 KB (min 11, max 66, IQR 6) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 361 / 379 ms (min 325, max 379, IQR 17) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 74 | 82 | 8 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 82 | 86 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 88 | 93 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 93 | 98 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 98 | 121 | 23 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 116 | 210 | 94 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 181 | 186 | 5 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 229 | 267 | 38 |
| load-daos | ∥ | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50 @/d` | 200 | 6.2 KB | 229 | 343 | 114 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 0.0 KB | 342 | 449 | 107 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 5.3 KB | 230 | 360 | 130 |
| filter-stage | → | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.0 KB | 360 | 441 | 81 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 296 / 350 ms (min 289, max 350, IQR 7) |
| type-search | 660 / 711 ms (min 657, max 711, IQR 2) |
| filter-stage | 335 / 355 ms (min 316, max 355, IQR 13) |
| LCP (hard load) | 312 / 368 ms (min 304, max 368, IQR 8) |
| INP (max interaction, whole run) | 32 / 48 ms (min 32, max 48, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 23 / 23 MB (min 23, max 23, IQR 0) |
| data bytes per run | 33 / 95 KB (min 14, max 95, IQR 63) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 198 / 242 ms (min 193, max 242, IQR 8) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 75 | 83 | 8 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 83 | 87 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 88 | 94 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 94 | 99 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 99 | 107 | 8 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 106 | 122 | 16 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 119 | 175 | 56 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 200 | 235 | 35 |
| load-daos | ∥ | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50 @/d` | 200 | 4.3 KB | 201 | 237 | 36 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 236 | 295 | 59 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 313 | 334 | 21 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 3.5 KB | 635 | 661 | 26 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 259 / 292 ms (min 249, max 292, IQR 14) |
| type-search | 628 / 645 ms (min 623, max 645, IQR 4) |
| filter-stage | 355 / 374 ms (min 344, max 374, IQR 15) |
| LCP (hard load) | 268 / 304 ms (min 260, max 304, IQR 8) |
| INP (max interaction, whole run) | 40 / 56 ms (min 40, max 56, IQR 16) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 18 MB (min 17, max 18, IQR 0) |
| data bytes per run | 34 / 34 KB (min 21, max 34, IQR 0) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 161 / 179 ms (min 154, max 179, IQR 9) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 79 | 86 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 86 | 90 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 92 | 97 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 97 | 101 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 101 | 108 | 7 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 108 | 118 | 10 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 117 | 137 | 20 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 156 | 193 | 37 |
| load-daos | ∥ | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50 @/d` | 200 | 4.5 KB | 156 | 195 | 39 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 195 | 258 | 63 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 337 | 355 | 18 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 1.3 KB | 605 | 628 | 23 |

</details>
