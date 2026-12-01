# Journey baseline — `F-v2on`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 54 / 56 ms (min 47, max 56, IQR 5) |
| submit-to-dashboard | 833 / 877 ms (min 817, max 877, IQR 42) |
| LCP (hard load) | 88 / 96 ms (min 76, max 96, IQR 0) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 19 / 19 MB (min 16, max 19, IQR 0) |
| data bytes per run | 267 / 465 KB (min 4, max 465, IQR 294) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 474 / 569 ms (min 464, max 569, IQR 31) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.5 KB | 43 | 229 | 186 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 231 | 237 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 351 | 356 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 356 | 361 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 361 | 389 | 28 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 198.7 KB | 384 | 446 | 62 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 421 | 427 | 6 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 462 | 533 | 71 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 515 | 522 | 7 |
| submit-to-dashboard | → | `POST action:projects/pending-action-projects @/dashboard` | 200 | 262.9 KB | 522 | 623 | 101 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 66 / 77 ms (min 48, max 77, IQR 16) |
| submit-to-dashboard | 599 / 685 ms (min 574, max 685, IQR 25) |
| LCP (hard load) | 100 / 116 ms (min 76, max 116, IQR 20) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 308 / 347 ms (min 259, max 347, IQR 61) |
| JS heap at end | 27 / 28 MB (min 25, max 28, IQR 1) |
| data bytes per run | 168 / 247 KB (min 2, max 247, IQR 182) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 410 / 493 ms (min 398, max 493, IQR 8) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 51 | 238 | 187 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 240 | 246 | 6 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 0.0 KB | 360 | 494 | 134 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 468 | 474 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 474 | 478 | 4 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 478 | 496 | 18 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 496 | 509 | 13 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 507 | 561 | 54 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 52 / 56 ms (min 47, max 56, IQR 5) |
| submit-to-dashboard | 478 / 520 ms (min 466, max 520, IQR 5) |
| LCP (hard load) | 84 / 92 ms (min 80, max 92, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 192 / 203 ms (min 170, max 203, IQR 24) |
| JS heap at end | 20 / 21 MB (min 20, max 21, IQR 0) |
| data bytes per run | 108 / 141 KB (min 25, max 141, IQR 97) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 308 / 338 ms (min 299, max 338, IQR 7) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 50 | 233 | 183 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 236 | 241 | 5 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 106.2 KB | 349 | 416 | 67 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 399 | 404 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 404 | 407 | 3 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 407 | 418 | 11 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 9.7 KB | 418 | 429 | 11 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 428 | 450 | 22 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 386 / 433 ms (min 366, max 433, IQR 15) |
| type-search | 664 / 677 ms (min 655, max 677, IQR 5) |
| filter-stage | 363 / 368 ms (min 351, max 368, IQR 11) |
| open-project-filter | 177 / 236 ms (min 165, max 236, IQR 60) |
| LCP (hard load) | 332 / 372 ms (min 320, max 372, IQR 20) |
| INP (max interaction, whole run) | 40 / 56 ms (min 32, max 56, IQR 8) |
| long tasks (whole run) | 520 / 613 ms (min 491, max 613, IQR 46) |
| JS heap at end | 51 / 118 MB (min 51, max 118, IQR 0) |
| data bytes per run | 11 / 43 KB (min 8, max 43, IQR 0) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 354 / 377 ms (min 328, max 377, IQR 41) |

| click → content painted | n | median / p95 |
|---|---:|---|
| interaction, max | 5 | 40 / 56 ms (min 32, max 56, IQR 8) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 70 | 75 | 5 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 76 | 82 | 6 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 83 | 135 | 52 |
| load-daos | ∥ | `GET /api/auth/password-status` | 200 | 0.1 KB | 100 | 134 | 34 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 134 | 154 | 20 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 154 | 188 | 34 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 178 | 258 | 80 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 229 | 236 | 7 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 3.0 KB | 236 | 311 | 75 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 0.0 KB | 311 | 393 | 82 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 2.8 KB | 295 | 363 | 68 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.4 KB | 580 | 660 | 80 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 267 / 286 ms (min 259, max 286, IQR 6) |
| type-search | 612 / 625 ms (min 604, max 625, IQR 9) |
| filter-stage | 323 / 349 ms (min 319, max 349, IQR 5) |
| open-project-filter | 61 / 79 ms (min 50, max 79, IQR 3) |
| LCP (hard load) | 276 / 292 ms (min 264, max 292, IQR 8) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 19 MB (min 13, max 19, IQR 0) |
| data bytes per run | 76 / 92 KB (min 28, max 92, IQR 19) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 244 / 267 ms (min 237, max 267, IQR 4) |

| click → content painted | n | median / p95 |
|---|---:|---|
| interaction, max | 5 | 32 / 56 ms (min 32, max 56, IQR 0) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 63 | 70 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 70 | 74 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 76 | 110 | 34 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 87 | 110 | 23 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.0 KB | 108 | 121 | 13 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 121 | 130 | 9 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 130 | 143 | 13 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 140 | 219 | 79 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.4 KB | 203 | 228 | 25 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 228 | 258 | 30 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 316 | 349 | 33 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.5 KB | 580 | 603 | 23 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 215 / 233 ms (min 205, max 233, IQR 11) |
| type-search | 601 / 622 ms (min 596, max 622, IQR 18) |
| filter-stage | 322 / 339 ms (min 301, max 339, IQR 17) |
| open-project-filter | 41 / 49 ms (min 37, max 49, IQR 5) |
| LCP (hard load) | 220 / 244 ms (min 212, max 244, IQR 12) |
| INP (max interaction, whole run) | 32 / 48 ms (min 32, max 48, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 13 / 14 MB (min 13, max 14, IQR 0) |
| data bytes per run | 39 / 41 KB (min 15, max 41, IQR 12) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 184 / 196 ms (min 156, max 196, IQR 15) |

| click → content painted | n | median / p95 |
|---|---:|---|
| interaction, max | 5 | 24 / 40 ms (min 24, max 40, IQR 0) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 66 | 72 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 72 | 77 | 5 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 78 | 113 | 35 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 89 | 113 | 24 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 111 | 119 | 8 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 118 | 135 | 17 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 135 | 146 | 11 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 144 | 170 | 26 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.3 KB | 162 | 182 | 20 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 182 | 214 | 32 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 301 | 321 | 20 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 1.3 KB | 581 | 601 | 20 |

</details>

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 525 / 560 ms (min 506, max 560, IQR 22) |
| LCP (hard load) | 244 / 276 ms (min 220, max 276, IQR 20) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 17 MB (min 17, max 17, IQR 0) |
| data bytes per run | 235 / 235 KB (min 3, max 235, IQR 32) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 201 / 226 ms (min 193, max 226, IQR 25) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 64 | 71 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 71 | 76 | 5 |
| load-dao-detail | → | `POST action:directions @/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 0.9 KB | 77 | 116 | 39 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 91 | 116 | 25 |
| load-dao-detail | → | `POST action:divisions @/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 1.6 KB | 112 | 137 | 25 |
| load-dao-detail | → | `POST action:users @/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 0.0 KB | 133 | 164 | 31 |
| load-dao-detail | → | `POST action:projectMasters @/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 198.7 KB | 157 | 238 | 81 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 0.1 KB | 191 | 197 | 6 |
| load-dao-detail | ∥ | `POST action:["951c17e6-02f3-e765-fb32-129f0c8e4fbd"] @/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 1.0 KB | 197 | 224 | 27 |
| load-dao-detail | → | `GET /api/documents/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd` | 200 | 0.6 KB | 518 | 525 | 7 |
| load-dao-detail | → | `GET /api/documents/dao/951c17e6-02f3-e765-fb32-129f0c8e4fbd/consultations?mine=current` | 200 | 0.1 KB | 519 | 525 | 6 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 518 / 540 ms (min 513, max 540, IQR 16) |
| consult-documents | 369 / 383 ms (min 273, max 383, IQR 15) |
| transmit-to-ce | 532 / 542 ms (min 518, max 542, IQR 7) |
| LCP (hard load) | 224 / 252 ms (min 220, max 252, IQR 16) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 15 / 15 MB (min 12, max 15, IQR 1) |
| data bytes per run | 1,713 / 9,505 KB (min 672, max 9,505, IQR 824) |
| data requests per run | 33 / 33  (min 29, max 33, IQR 0) |
| request critical path | 376 / 390 ms (min 281, max 390, IQR 25) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/703a02bb-b6a1-d4a7-a66b-23fb765221fc/download` | 200 | 200.0 KB | 19 | 33 | 14 |
| consult-documents | → | `POST /api/documents/703a02bb-b6a1-d4a7-a66b-23fb765221fc/consultations` | 200 | 0.3 KB | 34 | 98 | 64 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 42 | 50 | 8 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 42 | 50 | 8 |
| consult-documents | → | `GET /api/documents/75ba08bb-57c4-7a9b-6320-0a151c79ddd5/download` | 200 | 200.0 KB | 118 | 133 | 15 |
| consult-documents | → | `POST /api/documents/75ba08bb-57c4-7a9b-6320-0a151c79ddd5/consultations` | 200 | 0.3 KB | 134 | 197 | 63 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 142 | 150 | 8 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 142 | 150 | 8 |
| consult-documents | → | `GET /api/documents/885e6ab7-2c01-e1d2-d91b-91d1b7f56707/download` | 200 | 200.0 KB | 202 | 216 | 14 |
| consult-documents | → | `POST /api/documents/885e6ab7-2c01-e1d2-d91b-91d1b7f56707/consultations` | 200 | 0.3 KB | 217 | 281 | 64 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 225 | 232 | 7 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 225 | 233 | 8 |
| consult-documents | → | `GET /api/documents/d4a314c3-3027-e6eb-0ed2-f6dd8446862a/download` | 200 | 200.0 KB | 285 | 300 | 15 |
| consult-documents | → | `POST /api/documents/d4a314c3-3027-e6eb-0ed2-f6dd8446862a/consultations` | 200 | 0.3 KB | 300 | 364 | 64 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.4 KB | 309 | 317 | 8 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.4 KB | 309 | 317 | 8 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 58 | 65 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 66 | 70 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.3 KB | 71 | 82 | 11 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 81 | 84 | 3 |
| load-dao-detail | → | `POST action:divisions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.2 KB | 82 | 86 | 4 |
| load-dao-detail | → | `POST action:users @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.8 KB | 86 | 109 | 23 |
| load-dao-detail | → | `POST action:projectMasters @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 16.5 KB | 109 | 133 | 24 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 62.5 KB | 132 | 197 | 65 |
| load-dao-detail | → | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.1 KB | 181 | 211 | 30 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 506 | 511 | 5 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.1 KB | 506 | 512 | 6 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.1 KB | 506 | 512 | 6 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 506 | 513 | 7 |
| transmit-to-ce | · | `POST action:["projects/reference-check?kind=dao&reference=76796%2F2026&e @/dao/ee711141-de77-57` | 200 | 0.1 KB | 437 | 443 | 6 |
| transmit-to-ce | → | `POST action:projects/ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da` | 200 | 0.1 KB | 495 | 509 | 14 |
| transmit-to-ce | → | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.2 KB | 509 | 524 | 15 |
| transmit-to-ce | → | `POST action:notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 523 | 532 | 9 |

</details>

## J5 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 591 / 596 ms (min 532, max 596, IQR 60) |
| open-dossier-tab | 34 / 43 ms (min 26, max 43, IQR 14) |
| read-0 | 354 / 433 ms (min 225, max 433, IQR 114) |
| close-0 | 22 / 23 ms (min 16, max 23, IQR 4) |
| read-1 | 162 / 269 ms (min 152, max 269, IQR 7) |
| close-1 | 10 / 14 ms (min 9, max 14, IQR 1) |
| read-2 | 235 / 272 ms (min 165, max 272, IQR 65) |
| close-2 | 12 / 15 ms (min 10, max 15, IQR 3) |
| read-3 | 154 / 241 ms (min 139, max 241, IQR 85) |
| close-3 | 10 / 13 ms (min 9, max 13, IQR 1) |
| LCP (hard load) | 292 / 312 ms (min 240, max 312, IQR 52) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 14 / 15 MB (min 12, max 15, IQR 2) |
| data bytes per run | 5,593 / 9,489 KB (min 2,458, max 9,489, IQR 3,072) |
| data requests per run | 36 / 36  (min 36, max 36, IQR 0) |
| request critical path | 255 / 286 ms (min 242, max 286, IQR 33) |

| click → content painted | n | median / p95 |
|---|---:|---|
| pdf-read, 1,0 Mo | 7 | 238 / 384 ms (min 115, max 384, IQR 123) |
| pdf-read, 200 Ko | 9 | 115 / 244 ms (min 103, max 244, IQR 14) |
| pdf-read, 4,0 Mo | 4 | 255 / 358 ms (min 212, max 358, IQR 142) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| read-1 | · | `GET /api/documents/8eca6ff3-674b-ba88-ac36-221ff4854269/download` | 200 | 1.0 MB | 20 | 24 | 4 |
| read-1 | → | `POST /api/documents/8eca6ff3-674b-ba88-ac36-221ff4854269/consultations` | 200 | 0.3 KB | 107 | 168 | 61 |
| read-1 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 117 | 127 | 10 |
| read-1 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 117 | 127 | 10 |
| read-1 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 117 | 127 | 10 |
| read-3 | · | `GET /api/documents/562219b7-6019-53b4-ca17-23c20c291ad9/download` | 200 | 200.0 KB | 20 | 24 | 4 |
| read-3 | → | `POST /api/documents/562219b7-6019-53b4-ca17-23c20c291ad9/consultations` | 200 | 0.3 KB | 92 | 153 | 61 |
| read-3 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.4 KB | 103 | 111 | 8 |
| read-3 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.4 KB | 103 | 112 | 9 |
| read-3 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.4 KB | 103 | 112 | 9 |
| read-0 | · | `GET /api/documents/d4ece605-c21d-3e32-e8ee-144698b5cc95/download` | 200 | 4.0 MB | 32 | 39 | 7 |
| read-0 | → | `POST /api/documents/d4ece605-c21d-3e32-e8ee-144698b5cc95/consultations` | 200 | 0.3 KB | 268 | 332 | 64 |
| read-0 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 277 | 287 | 10 |
| read-0 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 277 | 287 | 10 |
| read-0 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 277 | 287 | 10 |
| read-2 | · | `GET /api/documents/4096acb8-d18a-266c-32b4-ebcd3f731919/download` | 200 | 200.0 KB | 32 | 37 | 5 |
| read-2 | → | `POST /api/documents/4096acb8-d18a-266c-32b4-ebcd3f731919/consultations` | 200 | 0.3 KB | 104 | 165 | 61 |
| read-2 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 112 | 122 | 10 |
| read-2 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 112 | 122 | 10 |
| read-2 | ∥ | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.3 KB | 112 | 122 | 10 |
| open-dossier-tab | · | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 0.6 KB | 34 | 37 | 3 |
| open-dossier-tab | → | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.1 KB | 34 | 42 | 8 |
| open-dossier-tab | → | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.1 KB | 34 | 42 | 8 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 83 | 91 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 91 | 97 | 6 |
| load-dao-detail | → | `POST action:directions @/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 0.3 KB | 100 | 144 | 44 |
| load-dao-detail | ∥ | `GET /api/auth/password-status` | 200 | 0.2 KB | 113 | 144 | 31 |
| load-dao-detail | → | `POST action:divisions @/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 0.2 KB | 144 | 166 | 22 |
| load-dao-detail | → | `POST action:users @/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 1.8 KB | 164 | 182 | 18 |
| load-dao-detail | → | `POST action:projectMasters @/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 0.0 KB | 181 | 197 | 16 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 62.5 KB | 194 | 272 | 78 |
| load-dao-detail | → | `POST action:e1ac5fc4-e094-8e39-551a-8bb10646a744 @/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 1.2 KB | 251 | 289 | 38 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 588 | 593 | 5 |
| load-dao-detail | → | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.1 KB | 588 | 594 | 6 |
| load-dao-detail | → | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744` | 200 | 0.6 KB | 588 | 595 | 7 |
| load-dao-detail | → | `GET /api/documents/dao/e1ac5fc4-e094-8e39-551a-8bb10646a744/consultations?mine=current` | 200 | 0.1 KB | 588 | 595 | 7 |

</details>

## J5 — ST_AUTHOR

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 504 / 584 ms (min 486, max 584, IQR 12) |
| upload-docx | 55 / 63 ms (min 44, max 63, IQR 6) |
| preview-docx | 71 / 78 ms (min 64, max 78, IQR 10) |
| close-preview | 11 / 15 ms (min 10, max 15, IQR 4) |
| replace-file | 309 / 344 ms (min 299, max 344, IQR 33) |
| LCP (hard load) | 196 / 276 ms (min 184, max 276, IQR 12) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 13 / 17 MB (min 12, max 17, IQR 5) |
| data bytes per run | 21 / 22 KB (min 16, max 22, IQR 5) |
| data requests per run | 18 / 18  (min 18, max 18, IQR 0) |
| request critical path | 158 / 220 ms (min 145, max 220, IQR 24) |

| click → content painted | n | median / p95 |
|---|---:|---|
| docx-preview, 6 Ko | 5 | 71 / 78 ms (min 64, max 78, IQR 10) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| upload-docx | · | `POST /api/documents/upload` | 201 | 0.7 KB | 22 | 32 | 10 |
| preview-docx | · | `GET /api/documents/693d0bda-7528-48b4-ae34-ceee942e3b3a/download` | 200 | 5.6 KB | 26 | 28 | 2 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 60 | 66 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 67 | 71 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 0.2 KB | 73 | 104 | 31 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 84 | 104 | 20 |
| load-dao-detail | → | `POST action:divisions @/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 0.3 KB | 102 | 111 | 9 |
| load-dao-detail | → | `POST action:users @/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 1.0 KB | 110 | 133 | 23 |
| load-dao-detail | → | `POST action:projectMasters @/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 5.0 KB | 133 | 141 | 8 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 6.4 KB | 141 | 153 | 12 |
| load-dao-detail | → | `POST action:e7753249-db36-0d6c-416f-14f12521ecd5 @/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 0.9 KB | 151 | 175 | 24 |
| load-dao-detail | → | `GET /api/documents/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 0.4 KB | 487 | 494 | 7 |
| load-dao-detail | → | `GET /api/documents/dao/e7753249-db36-0d6c-416f-14f12521ecd5/consultations?mine=current` | 200 | 0.1 KB | 487 | 494 | 7 |
| load-dao-detail | → | `GET /api/documents/dao/e7753249-db36-0d6c-416f-14f12521ecd5/consultations?mine=current` | 200 | 0.1 KB | 487 | 494 | 7 |
| replace-file | · | `PUT /api/documents/693d0bda-7528-48b4-ae34-ceee942e3b3a/replace-file` | 200 | 0.4 KB | 274 | 282 | 8 |
| replace-file | → | `GET /api/documents/dao/e7753249-db36-0d6c-416f-14f12521ecd5` | 200 | 0.5 KB | 281 | 287 | 6 |
| replace-file | → | `GET /api/documents/dao/e7753249-db36-0d6c-416f-14f12521ecd5/consultations?mine=current` | 200 | 0.1 KB | 288 | 298 | 10 |
| replace-file | → | `GET /api/documents/dao/e7753249-db36-0d6c-416f-14f12521ecd5/consultations?mine=current` | 200 | 0.1 KB | 288 | 298 | 10 |

</details>
