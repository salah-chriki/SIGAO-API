# Journey baseline — `step1-on`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 311 / 326 ms (min 307, max 326, IQR 5) |
| submit-to-dashboard | 4,931 / 5,121 ms (min 4,789, max 5,121, IQR 239) |
| LCP (hard load) | 404 / 416 ms (min 400, max 416, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 568 / 679 ms (min 556, max 679, IQR 82) |
| JS heap at end | 277 / 277 MB (min 269, max 277, IQR 1) |
| data bytes per run | 10,028 / 10,227 KB (min 10,027, max 10,227, IQR 1) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,524 / 4,693 ms (min 4,356, max 4,693, IQR 222) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 40 | 227 | 187 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 230 | 237 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 347 | 352 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 352 | 357 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 357 | 379 | 22 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 9.8 MB | 374 | 4438 | 4064 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 198.7 KB | 3287 | 3435 | 148 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3406 | 3411 | 5 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 4452 | 4515 | 63 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4502 | 4673 | 171 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 322 / 369 ms (min 307, max 369, IQR 46) |
| submit-to-dashboard | 738 / 755 ms (min 711, max 755, IQR 14) |
| LCP (hard load) | 400 / 412 ms (min 392, max 412, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 684 / 817 ms (min 596, max 817, IQR 27) |
| JS heap at end | 32 / 33 MB (min 32, max 33, IQR 1) |
| data bytes per run | 82 / 82 KB (min 65, max 82, IQR 0) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 559 / 577 ms (min 548, max 577, IQR 15) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 51 | 236 | 185 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 238 | 244 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 361 | 366 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 366 | 369 | 3 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 369 | 377 | 8 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 377 | 718 | 341 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 620 | 635 | 15 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 633 | 722 | 89 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 317 / 322 ms (min 312, max 322, IQR 7) |
| submit-to-dashboard | 610 / 689 ms (min 598, max 689, IQR 47) |
| LCP (hard load) | 412 / 420 ms (min 404, max 420, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 204 / 272 ms (min 200, max 272, IQR 4) |
| JS heap at end | 22 / 22 MB (min 21, max 22, IQR 0) |
| data bytes per run | 33 / 35 KB (min 2, max 35, IQR 10) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 455 / 499 ms (min 429, max 499, IQR 36) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 51 | 236 | 185 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 239 | 246 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 361 | 367 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.0 KB | 367 | 371 | 4 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 371 | 378 | 7 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 378 | 598 | 220 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 9.7 KB | 534 | 546 | 12 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 545 | 569 | 24 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 450 / 471 ms (min 432, max 471, IQR 31) |
| type-search | 684 / 704 ms (min 643, max 704, IQR 45) |
| filter-stage | 495 / 592 ms (min 415, max 592, IQR 96) |
| LCP (hard load) | 440 / 464 ms (min 412, max 464, IQR 32) |
| INP (max interaction, whole run) | 120 / 136 ms (min 120, max 136, IQR 16) |
| long tasks (whole run) | 958 / 1,021 ms (min 862, max 1,021, IQR 123) |
| JS heap at end | 153 / 154 MB (min 148, max 154, IQR 1) |
| data bytes per run | 17 / 72 KB (min 17, max 72, IQR 44) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 364 / 409 ms (min 334, max 409, IQR 15) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 86 | 93 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 94 | 98 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 100 | 106 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 106 | 111 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 111 | 135 | 24 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 131 | 230 | 99 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 200 | 206 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 246 | 277 | 31 |
| load-daos | ∥ | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50 @/d` | 200 | 6.2 KB | 246 | 354 | 108 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 0.0 KB | 353 | 434 | 81 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 5.3 KB | 257 | 405 | 148 |
| filter-stage | → | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 3.1 KB | 404 | 518 | 114 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 290 / 303 ms (min 250, max 303, IQR 20) |
| type-search | 648 / 697 ms (min 640, max 697, IQR 19) |
| filter-stage | 327 / 380 ms (min 320, max 380, IQR 7) |
| LCP (hard load) | 304 / 316 ms (min 256, max 316, IQR 32) |
| INP (max interaction, whole run) | 32 / 56 ms (min 24, max 56, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 23 / 23 MB (min 23, max 23, IQR 0) |
| data bytes per run | 33 / 79 KB (min 16, max 79, IQR 17) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 197 / 220 ms (min 192, max 220, IQR 21) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 73 | 79 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 80 | 84 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 85 | 91 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 91 | 96 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 96 | 103 | 7 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 103 | 120 | 17 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 117 | 173 | 56 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 198 | 229 | 31 |
| load-daos | ∥ | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50 @/d` | 200 | 4.3 KB | 198 | 232 | 34 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 231 | 288 | 57 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 311 | 331 | 20 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 3.5 KB | 615 | 641 | 26 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 242 / 276 ms (min 209, max 276, IQR 43) |
| type-search | 631 / 642 ms (min 615, max 642, IQR 16) |
| filter-stage | 325 / 375 ms (min 321, max 375, IQR 4) |
| LCP (hard load) | 244 / 280 ms (min 212, max 280, IQR 20) |
| INP (max interaction, whole run) | 40 / 48 ms (min 40, max 48, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 18 MB (min 17, max 18, IQR 0) |
| data bytes per run | 34 / 43 KB (min 10, max 43, IQR 13) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 175 / 181 ms (min 159, max 181, IQR 5) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 66 | 73 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 74 | 78 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 80 | 86 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 86 | 90 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 90 | 97 | 7 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 96 | 107 | 11 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 105 | 126 | 21 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 141 | 167 | 26 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50 @/d` | 200 | 4.5 KB | 141 | 169 | 28 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 169 | 230 | 61 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 306 | 325 | 19 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 0.0 KB | 613 | 635 | 22 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 884 / 919 ms (min 820, max 919, IQR 83) |
| consult-documents | 2,998 / 3,052 ms (min 2,840, max 3,052, IQR 91) |
| transmit-to-ce | 665 / 746 ms (min 639, max 746, IQR 75) |
| LCP (hard load) | 584 / 632 ms (min 520, max 632, IQR 80) |
| INP (max interaction, whole run) | 24 / 40 ms (min 24, max 40, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 29 / 29 MB (min 22, max 29, IQR 6) |
| data bytes per run | 1,843 / 4,780 KB (min 604, max 4,780, IQR 446) |
| data requests per run | 19 / 20  (min 18, max 20, IQR 2) |
| request critical path | 509 / 549 ms (min 456, max 549, IQR 68) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.6 KB | 52 | 53 | 1 |
| consult-documents | → | `GET /api/documents/16c62b2e-b7a8-94ba-2956-2ee4c3db73a4/download` | 200 | 200.0 KB | 99 | 112 | 13 |
| consult-documents | → | `GET /api/documents/3e6f13fe-e126-2308-04a1-03c242ade547/download` | 200 | 200.0 KB | 183 | 196 | 13 |
| consult-documents | → | `GET /api/documents/96aa6cd3-472e-052d-dcf2-2189e7c00919/download` | 200 | 200.0 KB | 282 | 297 | 15 |
| consult-documents | → | `GET /api/documents/9f37f646-eb38-d164-5856-10c81d287ddf/download` | 200 | 200.0 KB | 382 | 396 | 14 |
| consult-documents | → | `GET /api/documents/fdb8f894-d4f3-a308-a339-db870cbbd81b/download` | 200 | 1.0 MB | 2963 | 2980 | 17 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 65 | 72 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 73 | 76 | 3 |
| load-dao-detail | → | `POST action:directions @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.3 KB | 77 | 83 | 6 |
| load-dao-detail | → | `POST action:divisions @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.2 KB | 83 | 87 | 4 |
| load-dao-detail | → | `POST action:users @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.0 KB | 87 | 94 | 7 |
| load-dao-detail | → | `POST action:projectMasters @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 16.5 KB | 94 | 108 | 14 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.0 KB | 106 | 185 | 79 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 206 | 227 | 21 |
| load-dao-detail | → | `POST action:projects @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.0 KB | 206 | 567 | 361 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 879 | 883 | 4 |
| load-dao-detail | → | `GET /api/documents/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.6 KB | 880 | 883 | 3 |
| transmit-to-ce | · | `POST action:projects/8c24e303-6f39-bd8b-2d9f-125061824748 @/dao/8c24e303-6f39-bd8b-2d9f-1250618` | 200 | 0.1 KB | 296 | 310 | 14 |
| transmit-to-ce | → | `POST action:projects @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.0 KB | 310 | 642 | 332 |
| transmit-to-ce | → | `POST action:notifications @/dao/8c24e303-6f39-bd8b-2d9f-125061824748` | 200 | 0.5 KB | 642 | 652 | 10 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 735 / 763 ms (min 723, max 763, IQR 31) |
| upload-document | 145 / 182 ms (min 141, max 182, IQR 9) |
| LCP (hard load) | 408 / 444 ms (min 404, max 444, IQR 36) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 18 / 27 MB (min 17, max 27, IQR 6) |
| data bytes per run | 36 / 36 KB (min 26, max 36, IQR 10) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 347 / 368 ms (min 343, max 368, IQR 22) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 58 | 64 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 65 | 68 | 3 |
| load-dao-detail | → | `POST action:directions @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.3 KB | 69 | 73 | 4 |
| load-dao-detail | → | `POST action:divisions @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.3 KB | 73 | 76 | 3 |
| load-dao-detail | → | `POST action:users @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 1.3 KB | 76 | 82 | 6 |
| load-dao-detail | → | `POST action:projectMasters @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 9.7 KB | 82 | 92 | 10 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 22.7 KB | 91 | 133 | 42 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 147 | 166 | 19 |
| load-dao-detail | → | `POST action:projects @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.0 KB | 147 | 390 | 243 |
| load-dao-detail | → | `GET /api/documents/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.4 KB | 717 | 728 | 11 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 116 | 127 | 11 |

</details>
