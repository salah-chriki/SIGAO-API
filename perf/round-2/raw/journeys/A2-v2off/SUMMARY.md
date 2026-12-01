# Journey baseline — `A2-v2off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 52 / 61 ms (min 50, max 61, IQR 8) |
| submit-to-dashboard | 990 / 1,028 ms (min 964, max 1,028, IQR 34) |
| LCP (hard load) | 84 / 96 ms (min 80, max 96, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 20 / 20 MB (min 18, max 20, IQR 2) |
| data bytes per run | 265 / 267 KB (min 36, max 267, IQR 95) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 671 / 759 ms (min 614, max 759, IQR 60) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.5 KB | 49 | 265 | 216 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 267 | 274 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 378 | 385 | 7 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 385 | 390 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 390 | 414 | 24 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 409 | 516 | 107 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 489 | 497 | 8 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 534 | 601 | 67 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 582 | 732 | 150 |
| submit-to-dashboard | → | `POST action:projects/pending-action-projects @/dashboard` | 200 | 262.9 KB | 732 | 846 | 114 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 52 / 56 ms (min 50, max 56, IQR 4) |
| submit-to-dashboard | 615 / 693 ms (min 597, max 693, IQR 44) |
| LCP (hard load) | 84 / 96 ms (min 84, max 96, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 286 / 319 ms (min 279, max 319, IQR 4) |
| JS heap at end | 28 / 28 MB (min 26, max 28, IQR 1) |
| data bytes per run | 82 / 247 KB (min 3, max 247, IQR 165) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 449 / 517 ms (min 419, max 517, IQR 15) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 46 | 236 | 190 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 239 | 246 | 7 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 0.0 KB | 358 | 502 | 144 |
| submit-to-dashboard | ∥ | `POST action:directions @/dashboard` | 200 | 0.3 KB | 461 | 468 | 7 |
| submit-to-dashboard | ∥ | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 468 | 475 | 7 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 475 | 503 | 28 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 16.5 KB | 486 | 505 | 19 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 505 | 566 | 61 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 53 / 63 ms (min 51, max 63, IQR 10) |
| submit-to-dashboard | 509 / 622 ms (min 497, max 622, IQR 51) |
| LCP (hard load) | 88 / 104 ms (min 84, max 104, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 211 / 268 ms (min 193, max 268, IQR 14) |
| JS heap at end | 20 / 20 MB (min 20, max 20, IQR 0) |
| data bytes per run | 35 / 141 KB (min 2, max 141, IQR 106) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 341 / 435 ms (min 322, max 435, IQR 50) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 39 | 228 | 189 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 231 | 238 | 7 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 0.0 KB | 348 | 434 | 86 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 408 | 413 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 413 | 420 | 7 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 420 | 437 | 17 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 9.7 KB | 437 | 457 | 20 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 456 | 478 | 22 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 425 / 437 ms (min 406, max 437, IQR 21) |
| type-search | 655 / 686 ms (min 642, max 686, IQR 16) |
| filter-stage | 552 / 673 ms (min 516, max 673, IQR 11) |
| LCP (hard load) | 396 / 400 ms (min 372, max 400, IQR 0) |
| INP (max interaction, whole run) | 184 / 208 ms (min 168, max 208, IQR 24) |
| long tasks (whole run) | 984 / 1,202 ms (min 966, max 1,202, IQR 53) |
| JS heap at end | 72 / 106 MB (min 72, max 106, IQR 12) |
| data bytes per run | 11 / 66 KB (min 9, max 66, IQR 34) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 391 / 415 ms (min 365, max 415, IQR 11) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 75 | 82 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 82 | 86 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 88 | 131 | 43 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 103 | 130 | 27 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.0 KB | 130 | 150 | 20 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 150 | 177 | 27 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 170 | 262 | 92 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 234 | 243 | 9 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 3.0 KB | 243 | 344 | 101 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 0.0 KB | 344 | 415 | 71 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.4 KB | 285 | 478 | 193 |
| filter-stage | → | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 2.8 KB | 477 | 554 | 77 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 323 / 344 ms (min 267, max 344, IQR 36) |
| type-search | 669 / 705 ms (min 655, max 705, IQR 22) |
| filter-stage | 339 / 360 ms (min 335, max 360, IQR 22) |
| LCP (hard load) | 332 / 360 ms (min 272, max 360, IQR 24) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 15 / 16 MB (min 15, max 16, IQR 0) |
| data bytes per run | 76 / 92 KB (min 13, max 92, IQR 3) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 276 / 320 ms (min 238, max 320, IQR 11) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 73 | 79 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 80 | 85 | 5 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 87 | 129 | 42 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 102 | 129 | 27 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 126 | 144 | 18 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 143 | 155 | 12 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 155 | 173 | 18 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 169 | 253 | 84 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.4 KB | 231 | 265 | 34 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 265 | 305 | 40 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 311 | 336 | 25 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.5 KB | 649 | 705 | 56 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 236 / 272 ms (min 223, max 272, IQR 4) |
| type-search | 649 / 659 ms (min 632, max 659, IQR 3) |
| filter-stage | 338 / 381 ms (min 330, max 381, IQR 17) |
| LCP (hard load) | 240 / 280 ms (min 228, max 280, IQR 4) |
| INP (max interaction, whole run) | 40 / 56 ms (min 40, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 16 / 17 MB (min 13, max 17, IQR 3) |
| data bytes per run | 32 / 41 KB (min 19, max 41, IQR 22) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 207 / 229 ms (min 192, max 229, IQR 22) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 73 | 80 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 80 | 85 | 5 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 86 | 127 | 41 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 102 | 128 | 26 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 125 | 140 | 15 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 134 | 153 | 19 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 153 | 165 | 12 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 163 | 190 | 27 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.3 KB | 182 | 204 | 22 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 204 | 237 | 33 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 317 | 337 | 20 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 1.3 KB | 627 | 648 | 21 |

</details>

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 570 / 613 ms (min 554, max 613, IQR 18) |
| LCP (hard load) | 284 / 344 ms (min 268, max 344, IQR 28) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 17 MB (min 16, max 17, IQR 0) |
| data bytes per run | 203 / 235 KB (min 203, max 235, IQR 32) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 238 / 301 ms (min 235, max 301, IQR 39) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 68 | 75 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 76 | 80 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.9 KB | 82 | 95 | 13 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 94 | 117 | 23 |
| load-dao-detail | → | `POST action:divisions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.6 KB | 95 | 118 | 23 |
| load-dao-detail | → | `POST action:users @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 31.9 KB | 118 | 162 | 44 |
| load-dao-detail | → | `POST action:projectMasters @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 198.7 KB | 161 | 274 | 113 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.1 KB | 227 | 236 | 9 |
| load-dao-detail | ∥ | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.1 KB | 236 | 259 | 23 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 560 | 569 | 9 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 559 / 574 ms (min 549, max 574, IQR 12) |
| consult-documents | 347 / 393 ms (min 262, max 393, IQR 6) |
| transmit-to-ce | 967 / 971 ms (min 944, max 971, IQR 11) |
| LCP (hard load) | 260 / 284 ms (min 256, max 284, IQR 20) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 14 / 14 MB (min 13, max 14, IQR 1) |
| data bytes per run | 1,630 / 9,485 KB (min 606, max 9,485, IQR 808) |
| data requests per run | 19 / 19  (min 18, max 19, IQR 0) |
| request critical path | 238 / 268 ms (min 219, max 268, IQR 20) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/06d6157d-6f60-beec-4a9e-679a47483f11/download` | 200 | 1.0 MB | 20 | 32 | 12 |
| consult-documents | → | `GET /api/documents/15952bda-58e1-4a42-4f01-eb2b4c1895d5/download` | 200 | 200.0 KB | 118 | 133 | 15 |
| consult-documents | → | `GET /api/documents/a37ba354-9aba-335f-e8bc-1d810f5f041d/download` | 200 | 200.0 KB | 201 | 216 | 15 |
| consult-documents | → | `GET /api/documents/c353f9d0-9c6b-064f-e1d8-ff6da4d20a22/download` | 200 | 200.0 KB | 285 | 300 | 15 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 67 | 74 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 75 | 79 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.3 KB | 81 | 114 | 33 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 92 | 114 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.2 KB | 114 | 127 | 13 |
| load-dao-detail | → | `POST action:users @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.8 KB | 126 | 143 | 17 |
| load-dao-detail | → | `POST action:projectMasters @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.0 KB | 143 | 159 | 16 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 62.5 KB | 157 | 232 | 75 |
| load-dao-detail | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.0 KB | 214 | 250 | 36 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 543 | 547 | 4 |
| load-dao-detail | → | `GET /api/documents/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.6 KB | 544 | 549 | 5 |
| transmit-to-ce | · | `POST action:["projects/reference-check?kind=dao&reference=80519%2F2026&e @/dao/285083cd-5307-7f` | 200 | 0.1 KB | 436 | 443 | 7 |
| transmit-to-ce | → | `POST action:projects/285083cd-5307-7fc7-d315-315e6273f85f @/dao/285083cd-5307-7fc7-d315-315e627` | 200 | 0.1 KB | 930 | 944 | 14 |
| transmit-to-ce | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.1 KB | 943 | 962 | 19 |
| transmit-to-ce | → | `POST action:notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.5 KB | 960 | 970 | 10 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 556 / 606 ms (min 532, max 606, IQR 22) |
| upload-document | 143 / 189 ms (min 128, max 189, IQR 9) |
| LCP (hard load) | 228 / 288 ms (min 208, max 288, IQR 20) |
| INP (max interaction, whole run) | 32 / 40 ms (min 32, max 40, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 16 / 18 MB (min 14, max 18, IQR 3) |
| data bytes per run | 27 / 36 KB (min 4, max 36, IQR 32) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 184 / 226 ms (min 173, max 226, IQR 31) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 70 | 77 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 78 | 88 | 10 |
| load-dao-detail | → | `POST action:directions @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.3 KB | 91 | 133 | 42 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 105 | 132 | 27 |
| load-dao-detail | → | `POST action:divisions @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.0 KB | 131 | 143 | 12 |
| load-dao-detail | → | `POST action:users @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 1.3 KB | 140 | 162 | 22 |
| load-dao-detail | → | `POST action:projectMasters @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 9.7 KB | 162 | 174 | 12 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 22.7 KB | 173 | 201 | 28 |
| load-dao-detail | → | `POST action:["11777e7d-0b7f-b7b8-2898-a89fc3fc6adf"] @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 1.3 KB | 191 | 220 | 29 |
| load-dao-detail | → | `GET /api/documents/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.1 KB | 545 | 556 | 11 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 100 | 108 | 8 |

</details>
