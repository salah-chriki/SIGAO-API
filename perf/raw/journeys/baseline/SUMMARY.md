# Journey baseline — `baseline`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 339 / 379 ms (min 303, max 379, IQR 53) |
| submit-to-dashboard | 5,534 / 5,683 ms (min 5,202, max 5,683, IQR 164) |
| LCP (hard load) | 404 / 412 ms (min 384, max 412, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 604 / 626 ms (min 590, max 626, IQR 18) |
| JS heap at end | 276 / 276 MB (min 268, max 276, IQR 1) |
| data bytes per run | 198 / 9,770 KB (min 33, max 9,770, IQR 198) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 5,094 / 5,268 ms (min 4,768, max 5,268, IQR 184) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 48 | 256 | 208 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 259 | 265 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 375 | 381 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 381 | 387 | 6 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 29.2 KB | 387 | 414 | 27 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 408 | 5034 | 4626 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 3716 | 3910 | 194 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3883 | 3890 | 7 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 165.2 KB | 5049 | 5107 | 58 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 5093 | 5250 | 157 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 307 / 334 ms (min 299, max 334, IQR 7) |
| submit-to-dashboard | 918 / 1,006 ms (min 863, max 1,006, IQR 89) |
| LCP (hard load) | 396 / 424 ms (min 392, max 424, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 670 / 742 ms (min 563, max 742, IQR 36) |
| JS heap at end | 32 / 33 MB (min 32, max 33, IQR 0) |
| data bytes per run | 19 / 765 KB (min 3, max 765, IQR 77) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 594 / 645 ms (min 553, max 645, IQR 61) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 48 | 254 | 206 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 256 | 262 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 368 | 374 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 374 | 379 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.6 KB | 378 | 385 | 7 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 385 | 749 | 364 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 654 | 671 | 17 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.0 KB | 669 | 904 | 235 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 327 / 358 ms (min 309, max 358, IQR 7) |
| submit-to-dashboard | 741 / 810 ms (min 698, max 810, IQR 16) |
| LCP (hard load) | 408 / 424 ms (min 392, max 424, IQR 20) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 217 / 266 ms (min 184, max 266, IQR 32) |
| JS heap at end | 38 / 38 MB (min 21, max 38, IQR 17) |
| data bytes per run | 519 / 540 KB (min 12, max 540, IQR 520) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 482 / 546 ms (min 446, max 546, IQR 30) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 49 | 241 | 192 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 243 | 249 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 355 | 361 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 361 | 366 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 366 | 373 | 7 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 507.1 KB | 372 | 641 | 269 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 9.7 KB | 558 | 573 | 15 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.3 KB | 572 | 739 | 167 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 8,731 / 9,041 ms (min 8,324, max 9,041, IQR 382) |
| type-search | 1,701 / 1,808 ms (min 1,591, max 1,808, IQR 11) |
| filter-stage | 485 / 511 ms (min 411, max 511, IQR 58) |
| LCP (hard load) | 8,736 / 9,048 ms (min 8,332, max 9,048, IQR 372) |
| INP (max interaction, whole run) | 560 / 624 ms (min 512, max 624, IQR 72) |
| long tasks (whole run) | 4,196 / 4,521 ms (min 3,960, max 4,521, IQR 130) |
| JS heap at end | 262 / 265 MB (min 257, max 265, IQR 7) |
| data bytes per run | 32 / 230 KB (min 3, max 230, IQR 197) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 8,631 / 8,930 ms (min 8,225, max 8,930, IQR 369) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 70 | 77 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 78 | 81 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 82 | 87 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 87 | 91 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 29.2 KB | 91 | 113 | 22 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 109 | 4406 | 4297 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 3320 | 3457 | 137 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3434 | 3440 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4438 | 4479 | 41 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 4438 | 8731 | 4293 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 1,160 / 1,333 ms (min 1,084, max 1,333, IQR 23) |
| type-search | 535 / 549 ms (min 525, max 549, IQR 15) |
| filter-stage | 317 / 321 ms (min 290, max 321, IQR 6) |
| LCP (hard load) | 1,180 / 1,356 ms (min 1,096, max 1,356, IQR 28) |
| INP (max interaction, whole run) | 56 / 72 ms (min 56, max 72, IQR 0) |
| long tasks (whole run) | 279 / 388 ms (min 225, max 388, IQR 4) |
| JS heap at end | 34 / 36 MB (min 34, max 36, IQR 1) |
| data bytes per run | 35 / 51 KB (min 19, max 51, IQR 2) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 936 / 960 ms (min 824, max 960, IQR 13) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 72 | 78 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 79 | 83 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 84 | 89 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 89 | 94 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.6 KB | 94 | 101 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 101 | 491 | 390 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 376 | 393 | 17 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.0 KB | 391 | 635 | 244 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 663 | 694 | 31 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 32.1 KB | 663 | 1182 | 519 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 756 / 841 ms (min 635, max 841, IQR 79) |
| type-search | 464 / 505 ms (min 443, max 505, IQR 3) |
| filter-stage | 314 / 326 ms (min 292, max 326, IQR 29) |
| LCP (hard load) | 780 / 856 ms (min 700, max 856, IQR 88) |
| INP (max interaction, whole run) | 40 / 64 ms (min 40, max 64, IQR 0) |
| long tasks (whole run) | 156 / 196 ms (min 130, max 196, IQR 13) |
| JS heap at end | 26 / 27 MB (min 20, max 27, IQR 0) |
| data bytes per run | 44 / 538 KB (min 2, max 538, IQR 465) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 619 / 688 ms (min 494, max 688, IQR 54) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 69 | 76 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 77 | 80 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 82 | 87 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 87 | 91 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.2 KB | 91 | 98 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 98 | 336 | 238 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 274 | 290 | 16 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 22.3 KB | 289 | 422 | 133 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 441 | 472 | 31 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 19.4 KB | 441 | 749 | 308 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 986 / 1,052 ms (min 935, max 1,052, IQR 42) |
| consult-documents | 2,955 / 3,041 ms (min 2,920, max 3,041, IQR 67) |
| transmit-to-ce | 719 / 772 ms (min 690, max 772, IQR 74) |
| LCP (hard load) | 716 / 796 ms (min 668, max 796, IQR 32) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 69 / 70 MB (min 23, max 70, IQR 40) |
| data bytes per run | 1,845 / 5,463 KB (min 682, max 5,463, IQR 885) |
| data requests per run | 19 / 20  (min 18, max 20, IQR 0) |
| request critical path | 461 / 545 ms (min 449, max 545, IQR 7) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.5 KB | 51 | 57 | 6 |
| consult-documents | → | `GET /api/documents/167f53f7-f708-f587-5926-f07b89ffa1a7/download` | 200 | 200.0 KB | 133 | 147 | 14 |
| consult-documents | → | `GET /api/documents/3df557d8-f07a-d057-4a05-9a00cf578d20/download` | 200 | 200.0 KB | 216 | 230 | 14 |
| consult-documents | → | `GET /api/documents/a5886ee5-f7a0-4e8b-96e3-a1f51ccd175a/download` | 200 | 200.0 KB | 2816 | 2831 | 15 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 67 | 80 | 13 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 80 | 85 | 5 |
| load-dao-detail | → | `POST action:directions @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.3 KB | 87 | 101 | 14 |
| load-dao-detail | → | `POST action:divisions @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.2 KB | 101 | 110 | 9 |
| load-dao-detail | → | `POST action:users @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 1.6 KB | 109 | 141 | 32 |
| load-dao-detail | → | `POST action:projects @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.0 KB | 141 | 561 | 420 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 16.5 KB | 466 | 490 | 24 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 61.0 KB | 488 | 736 | 248 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 757 | 803 | 46 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 1048 | 1050 | 2 |
| load-dao-detail | → | `GET /api/documents/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.5 KB | 1048 | 1052 | 4 |
| transmit-to-ce | · | `POST action:projects/d0056b17-b7f2-cd4c-c30d-285a20530ef5 @/dao/d0056b17-b7f2-cd4c-c30d-285a205` | 200 | 0.0 KB | 321 | 355 | 34 |
| transmit-to-ce | → | `POST action:projects @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.0 KB | 355 | 708 | 353 |
| transmit-to-ce | → | `POST action:notifications @/dao/d0056b17-b7f2-cd4c-c30d-285a20530ef5` | 200 | 0.6 KB | 708 | 719 | 11 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 795 / 874 ms (min 784, max 874, IQR 68) |
| upload-document | 146 / 195 ms (min 139, max 195, IQR 7) |
| LCP (hard load) | 488 / 572 ms (min 480, max 572, IQR 68) |
| INP (max interaction, whole run) | 48 / 56 ms (min 48, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 20 / 20 MB (min 20, max 20, IQR 0) |
| data bytes per run | 510 / 542 KB (min 11, max 542, IQR 475) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 333 / 384 ms (min 306, max 384, IQR 40) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 64 | 71 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 72 | 75 | 3 |
| load-dao-detail | → | `POST action:directions @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.3 KB | 76 | 81 | 5 |
| load-dao-detail | → | `POST action:divisions @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.3 KB | 81 | 85 | 4 |
| load-dao-detail | → | `POST action:users @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 1.2 KB | 85 | 91 | 6 |
| load-dao-detail | → | `POST action:projects @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 507.1 KB | 91 | 353 | 262 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 9.7 KB | 282 | 294 | 12 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 22.3 KB | 293 | 431 | 138 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 449 | 485 | 36 |
| load-dao-detail | → | `GET /api/documents/dao/11777e7d-0b7f-b7b8-2898-a89fc3fc6adf` | 200 | 0.1 KB | 784 | 794 | 10 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 107 | 117 | 10 |

</details>
