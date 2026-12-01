# Journey baseline — `B-v2on`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 50 / 56 ms (min 48, max 56, IQR 1) |
| submit-to-dashboard | 963 / 1,042 ms (min 952, max 1,042, IQR 43) |
| LCP (hard load) | 80 / 96 ms (min 76, max 96, IQR 0) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 18 / 19 MB (min 17, max 19, IQR 1) |
| data bytes per run | 201 / 298 KB (min 4, max 298, IQR 263) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 670 / 745 ms (min 625, max 745, IQR 38) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.5 KB | 40 | 222 | 182 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 225 | 230 | 5 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.0 KB | 336 | 341 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 341 | 346 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 31.9 KB | 346 | 369 | 23 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 364 | 460 | 96 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.0 KB | 433 | 442 | 9 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 166.4 KB | 476 | 541 | 65 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 524 | 676 | 152 |
| submit-to-dashboard | → | `POST action:projects/pending-action-projects @/dashboard` | 200 | 0.0 KB | 676 | 768 | 92 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 53 / 61 ms (min 50, max 61, IQR 1) |
| submit-to-dashboard | 650 / 662 ms (min 586, max 662, IQR 11) |
| LCP (hard load) | 84 / 104 ms (min 84, max 104, IQR 0) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 296 / 366 ms (min 289, max 366, IQR 30) |
| JS heap at end | 26 / 28 MB (min 23, max 28, IQR 2) |
| data bytes per run | 231 / 231 KB (min 19, max 231, IQR 166) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 465 / 499 ms (min 411, max 499, IQR 39) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 51 | 242 | 191 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 247 | 257 | 10 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 165.6 KB | 359 | 489 | 130 |
| submit-to-dashboard | ∥ | `POST action:directions @/dashboard` | 200 | 0.3 KB | 451 | 457 | 6 |
| submit-to-dashboard | ∥ | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 457 | 464 | 7 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 464 | 491 | 27 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 491 | 507 | 16 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 506 | 579 | 73 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 58 / 60 ms (min 53, max 60, IQR 4) |
| submit-to-dashboard | 517 / 560 ms (min 493, max 560, IQR 39) |
| LCP (hard load) | 96 / 104 ms (min 88, max 104, IQR 12) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 209 / 235 ms (min 198, max 235, IQR 7) |
| JS heap at end | 20 / 20 MB (min 20, max 20, IQR 0) |
| data bytes per run | 131 / 141 KB (min 25, max 141, IQR 23) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 338 / 365 ms (min 323, max 365, IQR 22) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 45 | 232 | 187 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 235 | 242 | 7 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 106.2 KB | 349 | 440 | 91 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 416 | 422 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.0 KB | 422 | 438 | 16 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 428 | 441 | 13 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 441 | 458 | 17 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.0 KB | 457 | 480 | 23 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 398 / 466 ms (min 384, max 466, IQR 27) |
| type-search | 645 / 1,099 ms (min 624, max 1,099, IQR 38) |
| filter-stage | 571 / 617 ms (min 537, max 617, IQR 24) |
| LCP (hard load) | 352 / 440 ms (min 340, max 440, IQR 32) |
| INP (max interaction, whole run) | 176 / 216 ms (min 168, max 216, IQR 16) |
| long tasks (whole run) | 964 / 1,070 ms (min 949, max 1,070, IQR 22) |
| JS heap at end | 72 / 101 MB (min 72, max 101, IQR 11) |
| data bytes per run | 11 / 210 KB (min 11, max 210, IQR 87) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 385 / 411 ms (min 371, max 411, IQR 29) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 71 | 77 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 77 | 82 | 5 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 84 | 124 | 40 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 98 | 124 | 26 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 121 | 138 | 17 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 137 | 166 | 29 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 159 | 247 | 88 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 221 | 227 | 6 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 3.0 KB | 227 | 301 | 74 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 0.0 KB | 301 | 388 | 87 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.4 KB | 274 | 450 | 176 |
| filter-stage | → | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 2.8 KB | 450 | 617 | 167 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 268 / 340 ms (min 264, max 340, IQR 46) |
| type-search | 658 / 677 ms (min 652, max 677, IQR 19) |
| filter-stage | 341 / 348 ms (min 330, max 348, IQR 3) |
| LCP (hard load) | 272 / 356 ms (min 268, max 356, IQR 0) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 15 / 16 MB (min 15, max 16, IQR 0) |
| data bytes per run | 92 / 92 KB (min 73, max 92, IQR 16) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 236 / 317 ms (min 217, max 317, IQR 72) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 69 | 75 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 76 | 80 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 82 | 118 | 36 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 95 | 119 | 24 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 116 | 123 | 7 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 123 | 139 | 16 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 139 | 157 | 18 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 155 | 222 | 67 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.4 KB | 206 | 229 | 23 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 229 | 264 | 35 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 315 | 340 | 25 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.5 KB | 647 | 673 | 26 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 231 / 263 ms (min 228, max 263, IQR 14) |
| type-search | 646 / 651 ms (min 645, max 651, IQR 4) |
| filter-stage | 342 / 344 ms (min 319, max 344, IQR 7) |
| LCP (hard load) | 236 / 272 ms (min 232, max 272, IQR 16) |
| INP (max interaction, whole run) | 40 / 56 ms (min 40, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 16 / 17 MB (min 13, max 17, IQR 2) |
| data bytes per run | 32 / 41 KB (min 32, max 41, IQR 9) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 198 / 221 ms (min 166, max 221, IQR 14) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 69 | 75 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 76 | 80 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 82 | 120 | 38 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 95 | 119 | 24 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 119 | 130 | 11 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 130 | 143 | 13 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 143 | 157 | 14 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 155 | 181 | 26 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.3 KB | 173 | 194 | 21 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 194 | 227 | 33 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 322 | 342 | 20 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 1.3 KB | 622 | 643 | 21 |

</details>

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 561 / 609 ms (min 548, max 609, IQR 4) |
| LCP (hard load) | 272 / 320 ms (min 268, max 320, IQR 4) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 17 MB (min 17, max 17, IQR 0) |
| data bytes per run | 203 / 235 KB (min 36, max 235, IQR 32) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 247 / 291 ms (min 239, max 291, IQR 10) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 64 | 71 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 72 | 76 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.9 KB | 77 | 111 | 34 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 89 | 111 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.6 KB | 108 | 124 | 16 |
| load-dao-detail | → | `POST action:users @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 31.9 KB | 117 | 153 | 36 |
| load-dao-detail | → | `POST action:projectMasters @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 198.7 KB | 153 | 268 | 115 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.1 KB | 224 | 230 | 6 |
| load-dao-detail | ∥ | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.1 KB | 230 | 263 | 33 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 553 | 560 | 7 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.1 KB | 554 | 560 | 6 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 552 / 575 ms (min 536, max 575, IQR 25) |
| consult-documents | 366 / 409 ms (min 293, max 409, IQR 17) |
| transmit-to-ce | 956 / 965 ms (min 949, max 965, IQR 10) |
| LCP (hard load) | 252 / 284 ms (min 240, max 284, IQR 28) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 12 / 15 MB (min 10, max 15, IQR 2) |
| data bytes per run | 1,651 / 9,505 KB (min 688, max 9,505, IQR 824) |
| data requests per run | 33 / 33  (min 29, max 33, IQR 0) |
| request critical path | 367 / 376 ms (min 280, max 376, IQR 10) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/703a02bb-b6a1-d4a7-a66b-23fb765221fc/download` | 200 | 200.0 KB | 21 | 33 | 12 |
| consult-documents | → | `POST /api/documents/703a02bb-b6a1-d4a7-a66b-23fb765221fc/consultations` | 200 | 0.3 KB | 34 | 99 | 65 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 43 | 51 | 8 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 43 | 52 | 9 |
| consult-documents | → | `GET /api/documents/75ba08bb-57c4-7a9b-6320-0a151c79ddd5/download` | 200 | 200.0 KB | 120 | 134 | 14 |
| consult-documents | → | `POST /api/documents/75ba08bb-57c4-7a9b-6320-0a151c79ddd5/consultations` | 200 | 0.3 KB | 135 | 199 | 64 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 144 | 151 | 7 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 144 | 152 | 8 |
| consult-documents | → | `GET /api/documents/885e6ab7-2c01-e1d2-d91b-91d1b7f56707/download` | 200 | 200.0 KB | 203 | 217 | 14 |
| consult-documents | → | `POST /api/documents/885e6ab7-2c01-e1d2-d91b-91d1b7f56707/consultations` | 200 | 0.3 KB | 218 | 277 | 59 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 226 | 235 | 9 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.3 KB | 226 | 235 | 9 |
| consult-documents | → | `GET /api/documents/d4a314c3-3027-e6eb-0ed2-f6dd8446862a/download` | 200 | 200.0 KB | 287 | 301 | 14 |
| consult-documents | → | `POST /api/documents/d4a314c3-3027-e6eb-0ed2-f6dd8446862a/consultations` | 200 | 0.3 KB | 302 | 365 | 63 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.4 KB | 311 | 318 | 7 |
| consult-documents | ∥ | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.4 KB | 311 | 318 | 7 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 65 | 72 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 73 | 77 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.3 KB | 78 | 113 | 35 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 90 | 113 | 23 |
| load-dao-detail | → | `POST action:divisions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.2 KB | 111 | 121 | 10 |
| load-dao-detail | → | `POST action:users @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.8 KB | 120 | 142 | 22 |
| load-dao-detail | → | `POST action:projectMasters @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.0 KB | 139 | 155 | 16 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 62.5 KB | 153 | 224 | 71 |
| load-dao-detail | → | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.1 KB | 205 | 242 | 37 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 542 | 548 | 6 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 542 | 549 | 7 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.1 KB | 542 | 550 | 8 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233/consultations?mine=current` | 200 | 0.1 KB | 542 | 552 | 10 |
| transmit-to-ce | · | `POST action:["projects/reference-check?kind=dao&reference=89892%2F2026&e @/dao/ee711141-de77-57` | 200 | 0.1 KB | 438 | 445 | 7 |
| transmit-to-ce | → | `POST action:projects/ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da` | 200 | 0.1 KB | 912 | 926 | 14 |
| transmit-to-ce | → | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.2 KB | 926 | 943 | 17 |
| transmit-to-ce | → | `POST action:notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 942 | 952 | 10 |

</details>

## J4 — ST

Runs: 0 ok, 5 failed.

- rep 1 failed: `locator.click: Timeout 30000ms exceeded.`
- rep 2 failed: `locator.click: Timeout 30000ms exceeded.`
- rep 3 failed: `locator.click: Timeout 30000ms exceeded.`
- rep 4 failed: `locator.click: Timeout 30000ms exceeded.`
- rep 5 failed: `locator.click: Timeout 30000ms exceeded.`
| step | median / p95 |
|---|---|
| LCP (hard load) | – |
| INP (max interaction, whole run) | – |
| long tasks (whole run) | – |
| JS heap at end | – |
| data bytes per run | – |
| data requests per run | – |
| request critical path | – |

## J5 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 567 / 592 ms (min 557, max 592, IQR 17) |
| open-dossier-tab | 42 / 52 ms (min 28, max 52, IQR 7) |
| read-0 | 284 / 353 ms (min 244, max 353, IQR 96) |
| close-0 | 19 / 31 ms (min 19, max 31, IQR 4) |
| read-1 | 183 / 328 ms (min 155, max 328, IQR 75) |
| close-1 | 12 / 20 ms (min 10, max 20, IQR 0) |
| read-2 | 236 / 279 ms (min 154, max 279, IQR 10) |
| close-2 | 12 / 17 ms (min 10, max 17, IQR 3) |
| read-3 | 165 / 230 ms (min 157, max 230, IQR 8) |
| close-3 | 12 / 16 ms (min 11, max 16, IQR 1) |
| LCP (hard load) | 272 / 304 ms (min 256, max 304, IQR 24) |
| INP (max interaction, whole run) | 32 / 40 ms (min 24, max 40, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 14 / 18 MB (min 12, max 18, IQR 1) |
| data bytes per run | 5,593 / 9,443 KB (min 2,475, max 9,443, IQR 3,056) |
| data requests per run | 36 / 36  (min 36, max 36, IQR 0) |
| request critical path | 271 / 299 ms (min 257, max 299, IQR 31) |

| click → content painted | n | median / p95 |
|---|---:|---|
| pdf-read, 1,0 Mo | 7 | 235 / 255 ms (min 114, max 255, IQR 122) |
| pdf-read, 200 Ko | 9 | 124 / 246 ms (min 115, max 246, IQR 123) |
| pdf-read, 4,0 Mo | 4 | 328 / 353 ms (min 235, max 353, IQR 107) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| read-1 | · | `GET /api/documents/b1622627-66e3-5836-cd31-8d1f11dcc6c5/download` | 200 | 200.0 KB | 27 | 29 | 2 |
| read-1 | → | `POST /api/documents/b1622627-66e3-5836-cd31-8d1f11dcc6c5/consultations` | 200 | 0.3 KB | 111 | 171 | 60 |
| read-1 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 121 | 133 | 12 |
| read-1 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 121 | 134 | 13 |
| read-1 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 122 | 133 | 11 |
| read-2 | · | `GET /api/documents/c85ea98c-731d-1dc2-a7f8-f7cc44052b5b/download` | 200 | 4.0 MB | 28 | 33 | 5 |
| read-2 | → | `POST /api/documents/c85ea98c-731d-1dc2-a7f8-f7cc44052b5b/consultations` | 200 | 0.3 KB | 212 | 279 | 67 |
| read-2 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 220 | 232 | 12 |
| read-2 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 220 | 232 | 12 |
| read-2 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 220 | 232 | 12 |
| read-3 | · | `GET /api/documents/38bf77f2-853c-2bdf-fa04-f91ae5e78952/download` | 200 | 200.0 KB | 28 | 32 | 4 |
| read-3 | → | `POST /api/documents/38bf77f2-853c-2bdf-fa04-f91ae5e78952/consultations` | 200 | 0.3 KB | 98 | 165 | 67 |
| read-3 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.4 KB | 106 | 119 | 13 |
| read-3 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.4 KB | 106 | 119 | 13 |
| read-3 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.4 KB | 106 | 120 | 14 |
| read-0 | · | `GET /api/documents/c360c897-2bae-20c5-e27b-9200f291d720/download` | 200 | 1.0 MB | 41 | 44 | 3 |
| read-0 | → | `POST /api/documents/c360c897-2bae-20c5-e27b-9200f291d720/consultations` | 200 | 0.3 KB | 219 | 284 | 65 |
| read-0 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 229 | 240 | 11 |
| read-0 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 229 | 241 | 12 |
| read-0 | ∥ | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.3 KB | 229 | 241 | 12 |
| open-dossier-tab | · | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.1 KB | 42 | 46 | 4 |
| open-dossier-tab | → | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.1 KB | 42 | 46 | 4 |
| open-dossier-tab | → | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 0.6 KB | 42 | 47 | 5 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 86 | 93 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 95 | 99 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 0.3 KB | 101 | 134 | 33 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 112 | 134 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 0.2 KB | 132 | 150 | 18 |
| load-dao-detail | → | `POST action:users @/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 1.8 KB | 149 | 168 | 19 |
| load-dao-detail | → | `POST action:projectMasters @/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 0.0 KB | 168 | 183 | 15 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 62.5 KB | 181 | 252 | 71 |
| load-dao-detail | → | `POST action:["345d8677-6dce-5eaa-9528-c72dff8c9bdf"] @/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 1.1 KB | 233 | 270 | 37 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 567 | 578 | 11 |
| load-dao-detail | → | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf` | 200 | 0.6 KB | 567 | 578 | 11 |
| load-dao-detail | → | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.1 KB | 567 | 578 | 11 |
| load-dao-detail | → | `GET /api/documents/dao/345d8677-6dce-5eaa-9528-c72dff8c9bdf/consultations?mine=current` | 200 | 0.1 KB | 567 | 579 | 12 |

</details>

## J5 — ST_AUTHOR

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 514 / 566 ms (min 505, max 566, IQR 27) |
| upload-docx | 60 / 139 ms (min 52, max 139, IQR 4) |
| preview-docx | 77 / 80 ms (min 63, max 80, IQR 17) |
| close-preview | 10 / 14 ms (min 9, max 14, IQR 0) |
| replace-file | 322 / 334 ms (min 303, max 334, IQR 16) |
| LCP (hard load) | 200 / 256 ms (min 192, max 256, IQR 28) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 17 MB (min 12, max 17, IQR 4) |
| data bytes per run | 22 / 22 KB (min 15, max 22, IQR 1) |
| data requests per run | 18 / 18  (min 18, max 18, IQR 0) |
| request critical path | 183 / 229 ms (min 168, max 229, IQR 20) |

| click → content painted | n | median / p95 |
|---|---:|---|
| docx-preview, 6 Ko | 5 | 77 / 80 ms (min 63, max 80, IQR 17) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| upload-docx | · | `POST /api/documents/upload` | 201 | 0.7 KB | 22 | 34 | 12 |
| preview-docx | · | `GET /api/documents/325af96f-cfb8-4779-bc45-730676a81776/download` | 200 | 5.6 KB | 36 | 39 | 3 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 82 | 90 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 90 | 95 | 5 |
| load-dao-detail | → | `POST action:directions @/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 0.2 KB | 97 | 131 | 34 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 109 | 132 | 23 |
| load-dao-detail | → | `POST action:divisions @/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 0.3 KB | 129 | 146 | 17 |
| load-dao-detail | → | `POST action:users @/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 1.0 KB | 140 | 167 | 27 |
| load-dao-detail | → | `POST action:projectMasters @/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 5.0 KB | 166 | 178 | 12 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 6.4 KB | 177 | 191 | 14 |
| load-dao-detail | → | `POST action:["84dec947-97de-0add-3754-a4a50cd788fc"] @/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 0.0 KB | 188 | 212 | 24 |
| load-dao-detail | → | `GET /api/documents/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 0.1 KB | 529 | 538 | 9 |
| load-dao-detail | → | `GET /api/documents/dao/84dec947-97de-0add-3754-a4a50cd788fc/consultations?mine=current` | 200 | 0.1 KB | 530 | 538 | 8 |
| load-dao-detail | → | `GET /api/documents/dao/84dec947-97de-0add-3754-a4a50cd788fc/consultations?mine=current` | 200 | 0.1 KB | 530 | 538 | 8 |
| replace-file | · | `PUT /api/documents/325af96f-cfb8-4779-bc45-730676a81776/replace-file` | 200 | 0.4 KB | 294 | 302 | 8 |
| replace-file | → | `GET /api/documents/dao/84dec947-97de-0add-3754-a4a50cd788fc` | 200 | 0.5 KB | 302 | 308 | 6 |
| replace-file | → | `GET /api/documents/dao/84dec947-97de-0add-3754-a4a50cd788fc/consultations?mine=current` | 200 | 0.1 KB | 308 | 321 | 13 |
| replace-file | → | `GET /api/documents/dao/84dec947-97de-0add-3754-a4a50cd788fc/consultations?mine=current` | 200 | 0.1 KB | 308 | 321 | 13 |

</details>
