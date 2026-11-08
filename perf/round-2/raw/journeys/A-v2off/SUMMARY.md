# Journey baseline — `A-v2off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 51 / 61 ms (min 51, max 61, IQR 2) |
| submit-to-dashboard | 997 / 1,057 ms (min 985, max 1,057, IQR 61) |
| LCP (hard load) | 84 / 100 ms (min 84, max 100, IQR 0) |
| INP (max interaction, whole run) | 16 / 16 ms (min 16, max 16, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 18 / 20 MB (min 15, max 20, IQR 1) |
| data bytes per run | 4 / 267 KB (min 2, max 267, IQR 261) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 708 / 808 ms (min 650, max 808, IQR 37) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.5 KB | 44 | 232 | 188 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 234 | 242 | 8 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 358 | 363 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 363 | 368 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 368 | 393 | 25 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 388 | 484 | 96 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 455 | 461 | 6 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 504 | 567 | 63 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 549 | 710 | 161 |
| submit-to-dashboard | → | `POST action:projects/pending-action-projects @/dashboard` | 200 | 0.0 KB | 710 | 867 | 157 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 50 / 59 ms (min 49, max 59, IQR 3) |
| submit-to-dashboard | 619 / 710 ms (min 609, max 710, IQR 6) |
| LCP (hard load) | 80 / 100 ms (min 80, max 100, IQR 0) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 291 / 316 ms (min 260, max 316, IQR 52) |
| JS heap at end | 26 / 28 MB (min 23, max 28, IQR 1) |
| data bytes per run | 81 / 247 KB (min 65, max 247, IQR 105) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 462 / 497 ms (min 437, max 497, IQR 24) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 49 | 268 | 219 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 271 | 277 | 6 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 0.0 KB | 392 | 514 | 122 |
| submit-to-dashboard | ∥ | `POST action:directions @/dashboard` | 200 | 0.3 KB | 482 | 488 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.0 KB | 488 | 497 | 9 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 497 | 515 | 18 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 16.5 KB | 515 | 531 | 16 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 528 | 584 | 56 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 48 / 55 ms (min 48, max 55, IQR 2) |
| submit-to-dashboard | 534 / 551 ms (min 476, max 551, IQR 38) |
| LCP (hard load) | 80 / 96 ms (min 80, max 96, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 186 / 204 ms (min 175, max 204, IQR 28) |
| JS heap at end | 20 / 20 MB (min 20, max 20, IQR 0) |
| data bytes per run | 108 / 141 KB (min 25, max 141, IQR 106) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 348 / 384 ms (min 312, max 384, IQR 33) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 49 | 243 | 194 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 246 | 253 | 7 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 106.2 KB | 365 | 461 | 96 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 432 | 439 | 7 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.0 KB | 439 | 460 | 21 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 449 | 462 | 13 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 462 | 475 | 13 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.0 KB | 474 | 499 | 25 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 399 / 462 ms (min 387, max 462, IQR 17) |
| type-search | 652 / 659 ms (min 636, max 659, IQR 16) |
| filter-stage | 553 / 662 ms (min 519, max 662, IQR 54) |
| LCP (hard load) | 380 / 432 ms (min 356, max 432, IQR 24) |
| INP (max interaction, whole run) | 168 / 208 ms (min 168, max 208, IQR 32) |
| long tasks (whole run) | 1,032 / 1,084 ms (min 937, max 1,084, IQR 92) |
| JS heap at end | 72 / 106 MB (min 72, max 106, IQR 0) |
| data bytes per run | 204 / 210 KB (min 11, max 210, IQR 199) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 388 / 447 ms (min 364, max 447, IQR 12) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 80 | 87 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 88 | 92 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 94 | 143 | 49 |
| load-daos | ∥ | `GET /api/auth/password-status` | 200 | 0.1 KB | 112 | 143 | 31 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 143 | 169 | 26 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 164 | 196 | 32 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 188 | 278 | 90 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 249 | 256 | 7 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 3.0 KB | 256 | 336 | 80 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 0.0 KB | 336 | 412 | 76 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.4 KB | 303 | 530 | 227 |
| filter-stage | → | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 2.8 KB | 530 | 603 | 73 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 278 / 312 ms (min 253, max 312, IQR 16) |
| type-search | 661 / 678 ms (min 652, max 678, IQR 21) |
| filter-stage | 333 / 344 ms (min 316, max 344, IQR 23) |
| LCP (hard load) | 284 / 324 ms (min 260, max 324, IQR 20) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 15 / 16 MB (min 15, max 16, IQR 0) |
| data bytes per run | 30 / 92 KB (min 13, max 92, IQR 46) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 234 / 260 ms (min 220, max 260, IQR 31) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 68 | 75 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 75 | 79 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 81 | 117 | 36 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 94 | 117 | 23 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.0 KB | 115 | 122 | 7 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 122 | 134 | 12 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 134 | 151 | 17 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 148 | 219 | 71 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.4 KB | 201 | 254 | 53 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 254 | 284 | 30 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 291 | 315 | 24 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.5 KB | 648 | 674 | 26 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 249 / 287 ms (min 218, max 287, IQR 29) |
| type-search | 625 / 664 ms (min 614, max 664, IQR 23) |
| filter-stage | 318 / 360 ms (min 294, max 360, IQR 25) |
| LCP (hard load) | 252 / 296 ms (min 224, max 296, IQR 28) |
| INP (max interaction, whole run) | 32 / 64 ms (min 32, max 64, IQR 8) |
| long tasks (whole run) | 0 / 50 ms (min 0, max 50, IQR 0) |
| JS heap at end | 14 / 16 MB (min 13, max 16, IQR 3) |
| data bytes per run | 41 / 41 KB (min 32, max 41, IQR 0) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 206 / 242 ms (min 187, max 242, IQR 20) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 85 | 91 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 92 | 96 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 98 | 136 | 38 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 110 | 136 | 26 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 133 | 152 | 19 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 149 | 162 | 13 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 162 | 177 | 15 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 172 | 201 | 29 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.3 KB | 192 | 216 | 24 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 216 | 248 | 32 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 277 | 300 | 23 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 1.3 KB | 591 | 614 | 23 |

</details>

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 544 / 573 ms (min 537, max 573, IQR 19) |
| LCP (hard load) | 252 / 296 ms (min 248, max 296, IQR 16) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 17 MB (min 16, max 17, IQR 0) |
| data bytes per run | 235 / 235 KB (min 203, max 235, IQR 0) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 219 / 255 ms (min 216, max 255, IQR 32) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 65 | 71 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 72 | 77 | 5 |
| load-dao-detail | → | `POST action:directions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.9 KB | 78 | 110 | 32 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 89 | 111 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.6 KB | 108 | 129 | 21 |
| load-dao-detail | → | `POST action:users @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 31.9 KB | 122 | 150 | 28 |
| load-dao-detail | → | `POST action:projectMasters @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 198.7 KB | 150 | 250 | 100 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.1 KB | 209 | 214 | 5 |
| load-dao-detail | ∥ | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.0 KB | 214 | 237 | 23 |
| load-dao-detail | → | `GET /api/documents/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.6 KB | 539 | 544 | 5 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 570 / 582 ms (min 530, max 582, IQR 27) |
| consult-documents | 350 / 372 ms (min 261, max 372, IQR 10) |
| transmit-to-ce | 951 / 963 ms (min 947, max 963, IQR 11) |
| LCP (hard load) | 280 / 292 ms (min 232, max 292, IQR 32) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 14 / 15 MB (min 13, max 15, IQR 0) |
| data bytes per run | 1,647 / 9,501 KB (min 685, max 9,501, IQR 778) |
| data requests per run | 19 / 19  (min 18, max 19, IQR 0) |
| request critical path | 264 / 272 ms (min 206, max 272, IQR 42) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/703a02bb-b6a1-d4a7-a66b-23fb765221fc/download` | 200 | 200.0 KB | 29 | 43 | 14 |
| consult-documents | → | `GET /api/documents/75ba08bb-57c4-7a9b-6320-0a151c79ddd5/download` | 200 | 200.0 KB | 128 | 141 | 13 |
| consult-documents | → | `GET /api/documents/885e6ab7-2c01-e1d2-d91b-91d1b7f56707/download` | 200 | 200.0 KB | 211 | 225 | 14 |
| consult-documents | → | `GET /api/documents/d4a314c3-3027-e6eb-0ed2-f6dd8446862a/download` | 200 | 200.0 KB | 294 | 308 | 14 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 75 | 83 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 83 | 87 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.3 KB | 89 | 123 | 34 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 101 | 123 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.2 KB | 122 | 136 | 14 |
| load-dao-detail | → | `POST action:users @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.8 KB | 134 | 152 | 18 |
| load-dao-detail | → | `POST action:projectMasters @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.0 KB | 152 | 167 | 15 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 62.5 KB | 165 | 266 | 101 |
| load-dao-detail | → | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.1 KB | 247 | 284 | 37 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 576 | 581 | 5 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 576 | 582 | 6 |
| transmit-to-ce | · | `POST action:["projects/reference-check?kind=dao&reference=73177%2F2026&e @/dao/ee711141-de77-57` | 200 | 0.1 KB | 453 | 460 | 7 |
| transmit-to-ce | → | `POST action:projects/ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da` | 200 | 0.1 KB | 909 | 922 | 13 |
| transmit-to-ce | → | `POST action:ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.2 KB | 922 | 938 | 16 |
| transmit-to-ce | → | `POST action:notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 937 | 947 | 10 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 543 / 569 ms (min 529, max 569, IQR 9) |
| upload-document | 134 / 178 ms (min 127, max 178, IQR 8) |
| LCP (hard load) | 212 / 236 ms (min 204, max 236, IQR 12) |
| INP (max interaction, whole run) | 40 / 56 ms (min 32, max 56, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 16 / 18 MB (min 14, max 18, IQR 3) |
| data bytes per run | 36 / 37 KB (min 27, max 37, IQR 10) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 189 / 208 ms (min 172, max 208, IQR 5) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 64 | 72 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 72 | 76 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.3 KB | 78 | 114 | 36 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 90 | 114 | 24 |
| load-dao-detail | → | `POST action:divisions @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.3 KB | 111 | 123 | 12 |
| load-dao-detail | → | `POST action:users @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 1.3 KB | 123 | 147 | 24 |
| load-dao-detail | → | `POST action:projectMasters @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.0 KB | 147 | 160 | 13 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 22.7 KB | 160 | 187 | 27 |
| load-dao-detail | → | `POST action:e57c1920-d74f-3771-8383-df3261cdaf81 @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 1.0 KB | 178 | 204 | 26 |
| load-dao-detail | → | `GET /api/documents/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.4 KB | 531 | 543 | 12 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 89 | 96 | 7 |

</details>
