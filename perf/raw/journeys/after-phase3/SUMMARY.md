# Journey baseline — `after-phase3`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 310 / 342 ms (min 304, max 342, IQR 8) |
| submit-to-dashboard | 4,835 / 5,345 ms (min 4,616, max 5,345, IQR 51) |
| LCP (hard load) | 404 / 432 ms (min 396, max 432, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 565 / 610 ms (min 542, max 610, IQR 28) |
| JS heap at end | 277 / 277 MB (min 270, max 277, IQR 1) |
| data bytes per run | 202 / 10,195 KB (min 4, max 10,195, IQR 10,024) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,427 / 4,899 ms (min 4,225, max 4,899, IQR 46) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 35 | 232 | 197 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 234 | 241 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 346 | 351 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 351 | 356 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 356 | 442 | 86 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 9.8 MB | 437 | 4340 | 3903 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 3207 | 3350 | 143 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3323 | 3330 | 7 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 4352 | 4413 | 61 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4399 | 4562 | 163 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 315 / 368 ms (min 305, max 368, IQR 39) |
| submit-to-dashboard | 757 / 779 ms (min 712, max 779, IQR 15) |
| LCP (hard load) | 400 / 412 ms (min 388, max 412, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 666 / 733 ms (min 609, max 733, IQR 6) |
| JS heap at end | 32 / 33 MB (min 32, max 33, IQR 0) |
| data bytes per run | 65 / 82 KB (min 65, max 82, IQR 0) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 575 / 606 ms (min 542, max 606, IQR 25) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 52 | 237 | 185 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 239 | 246 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 348 | 353 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 353 | 358 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 358 | 366 | 8 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 366 | 762 | 396 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 669 | 689 | 20 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 687 | 766 | 79 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 311 / 328 ms (min 308, max 328, IQR 14) |
| submit-to-dashboard | 626 / 644 ms (min 619, max 644, IQR 4) |
| LCP (hard load) | 396 / 408 ms (min 392, max 408, IQR 12) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 219 / 262 ms (min 182, max 262, IQR 37) |
| JS heap at end | 22 / 38 MB (min 21, max 38, IQR 1) |
| data bytes per run | 35 / 535 KB (min 12, max 535, IQR 501) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 463 / 477 ms (min 452, max 477, IQR 14) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 41 | 237 | 196 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 239 | 245 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 347 | 353 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 353 | 358 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 358 | 367 | 9 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 523.3 KB | 367 | 615 | 248 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 9.7 KB | 543 | 561 | 18 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.0 KB | 559 | 584 | 25 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 6,834 / 8,684 ms (min 6,654, max 8,684, IQR 457) |
| type-search | 1,555 / 1,948 ms (min 1,533, max 1,948, IQR 92) |
| filter-stage | 496 / 597 ms (min 481, max 597, IQR 10) |
| LCP (hard load) | 6,828 / 8,676 ms (min 6,652, max 8,676, IQR 456) |
| INP (max interaction, whole run) | 552 / 744 ms (min 544, max 744, IQR 16) |
| long tasks (whole run) | 4,546 / 6,215 ms (min 4,481, max 6,215, IQR 107) |
| JS heap at end | 326 / 331 MB (min 322, max 331, IQR 6) |
| data bytes per run | 510 / 10,027 KB (min 510, max 10,027, IQR 231) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 6,731 / 8,579 ms (min 6,559, max 8,579, IQR 485) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 78 | 87 | 9 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 87 | 91 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 92 | 98 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 98 | 102 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 102 | 123 | 21 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 119 | 4236 | 4117 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 3046 | 3246 | 200 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3213 | 3222 | 9 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4264 | 4302 | 38 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 507.5 KB | 4264 | 6834 | 2570 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 745 / 839 ms (min 699, max 839, IQR 32) |
| type-search | 445 / 451 ms (min 420, max 451, IQR 16) |
| filter-stage | 306 / 331 ms (min 297, max 331, IQR 5) |
| LCP (hard load) | 752 / 844 ms (min 720, max 844, IQR 28) |
| INP (max interaction, whole run) | 32 / 40 ms (min 24, max 40, IQR 8) |
| long tasks (whole run) | 287 / 371 ms (min 224, max 371, IQR 63) |
| JS heap at end | 38 / 38 MB (min 38, max 38, IQR 0) |
| data bytes per run | 98 / 114 KB (min 65, max 114, IQR 47) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 648 / 726 ms (min 627, max 726, IQR 49) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 71 | 78 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 79 | 83 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 84 | 90 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 90 | 95 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 95 | 103 | 8 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 103 | 444 | 341 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 351 | 370 | 19 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 368 | 448 | 80 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 471 | 498 | 27 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 471 | 755 | 284 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 484 / 555 ms (min 450, max 555, IQR 20) |
| type-search | 413 / 441 ms (min 405, max 441, IQR 8) |
| filter-stage | 332 / 345 ms (min 288, max 345, IQR 51) |
| LCP (hard load) | 564 / 568 ms (min 528, max 568, IQR 28) |
| INP (max interaction, whole run) | 40 / 56 ms (min 40, max 56, IQR 16) |
| long tasks (whole run) | 158 / 218 ms (min 145, max 218, IQR 10) |
| JS heap at end | 29 / 29 MB (min 28, max 29, IQR 1) |
| data bytes per run | 578 / 578 KB (min 44, max 578, IQR 0) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 401 / 488 ms (min 390, max 488, IQR 13) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 69 | 76 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 77 | 80 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 82 | 87 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 87 | 92 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 92 | 98 | 6 |
| load-daos | → | `POST action:projects @/daos` | 200 | 523.3 KB | 98 | 335 | 237 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 266 | 281 | 15 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 280 | 306 | 26 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 353 | 381 | 28 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 19.6 KB | 353 | 466 | 113 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 775 / 843 ms (min 757, max 843, IQR 22) |
| consult-documents | 2,946 / 3,120 ms (min 2,868, max 3,120, IQR 25) |
| transmit-to-ce | 676 / 704 ms (min 660, max 704, IQR 16) |
| LCP (hard load) | 516 / 584 ms (min 488, max 584, IQR 20) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 29 / 69 MB (min 29, max 69, IQR 1) |
| data bytes per run | 1,691 / 10,724 KB (min 667, max 10,724, IQR 839) |
| data requests per run | 19 / 21  (min 18, max 21, IQR 0) |
| request critical path | 424 / 483 ms (min 393, max 483, IQR 31) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 56 | 57 | 1 |
| consult-documents | → | `GET /api/documents/703a02bb-b6a1-d4a7-a66b-23fb765221fc/download` | 200 | 200.0 KB | 105 | 120 | 15 |
| consult-documents | → | `GET /api/documents/75ba08bb-57c4-7a9b-6320-0a151c79ddd5/download` | 200 | 200.0 KB | 188 | 202 | 14 |
| consult-documents | → | `GET /api/documents/885e6ab7-2c01-e1d2-d91b-91d1b7f56707/download` | 200 | 200.0 KB | 271 | 285 | 14 |
| consult-documents | → | `GET /api/documents/d4a314c3-3027-e6eb-0ed2-f6dd8446862a/download` | 200 | 200.0 KB | 2837 | 2851 | 14 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 67 | 73 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 74 | 78 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.3 KB | 79 | 84 | 5 |
| load-dao-detail | → | `POST action:divisions @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.2 KB | 84 | 88 | 4 |
| load-dao-detail | → | `POST action:users @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 1.8 KB | 88 | 97 | 9 |
| load-dao-detail | → | `POST action:projects @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.0 KB | 97 | 454 | 357 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.0 KB | 365 | 382 | 17 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 62.5 KB | 380 | 457 | 77 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 477 | 512 | 35 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 781 | 783 | 2 |
| load-dao-detail | → | `GET /api/documents/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 781 | 783 | 2 |
| transmit-to-ce | · | `POST action:projects/ee711141-de77-5705-9b0d-5b338da52233 @/dao/ee711141-de77-5705-9b0d-5b338da` | 200 | 0.1 KB | 300 | 313 | 13 |
| transmit-to-ce | → | `POST action:projects @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.0 KB | 312 | 666 | 354 |
| transmit-to-ce | → | `POST action:notifications @/dao/ee711141-de77-5705-9b0d-5b338da52233` | 200 | 0.5 KB | 666 | 675 | 9 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 693 / 700 ms (min 657, max 700, IQR 13) |
| upload-document | 147 / 169 ms (min 136, max 169, IQR 23) |
| LCP (hard load) | 388 / 404 ms (min 364, max 404, IQR 4) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 16) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 21 / 27 MB (min 20, max 27, IQR 2) |
| data bytes per run | 549 / 559 KB (min 526, max 559, IQR 10) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 315 / 320 ms (min 286, max 320, IQR 8) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 63 | 71 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 71 | 75 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 0.3 KB | 77 | 85 | 8 |
| load-dao-detail | → | `POST action:divisions @/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 0.3 KB | 85 | 91 | 6 |
| load-dao-detail | → | `POST action:users @/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 1.3 KB | 91 | 100 | 9 |
| load-dao-detail | → | `POST action:projects @/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 523.3 KB | 100 | 332 | 232 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 0.0 KB | 263 | 280 | 17 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 22.7 KB | 279 | 301 | 22 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 351 | 385 | 34 |
| load-dao-detail | → | `GET /api/documents/dao/f731302a-7875-f0c9-e37f-e28d3f238a95` | 200 | 0.4 KB | 686 | 700 | 14 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 113 | 123 | 10 |

</details>
