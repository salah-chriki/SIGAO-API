# Journey baseline — `step1-off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 329 / 365 ms (min 310, max 365, IQR 37) |
| submit-to-dashboard | 4,955 / 5,048 ms (min 4,585, max 5,048, IQR 227) |
| LCP (hard load) | 404 / 440 ms (min 392, max 440, IQR 16) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 567 / 601 ms (min 535, max 601, IQR 50) |
| JS heap at end | 276 / 278 MB (min 264, max 278, IQR 1) |
| data bytes per run | 202 / 10,227 KB (min 4, max 10,227, IQR 10,023) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,531 / 4,598 ms (min 4,174, max 4,598, IQR 202) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 58 | 248 | 190 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 251 | 259 | 8 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 360 | 366 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 366 | 372 | 6 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 372 | 396 | 24 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 391 | 4473 | 4082 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 198.7 KB | 3365 | 3524 | 159 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3497 | 3503 | 6 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 4492 | 4553 | 61 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4538 | 4692 | 154 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 322 / 379 ms (min 309, max 379, IQR 18) |
| submit-to-dashboard | 742 / 1,634 ms (min 673, max 1,634, IQR 60) |
| LCP (hard load) | 404 / 436 ms (min 392, max 436, IQR 12) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 655 / 866 ms (min 578, max 866, IQR 47) |
| JS heap at end | 32 / 33 MB (min 32, max 33, IQR 1) |
| data bytes per run | 82 / 82 KB (min 65, max 82, IQR 17) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 571 / 1,437 ms (min 511, max 1,437, IQR 52) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 43 | 233 | 190 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 236 | 243 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 347 | 353 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 353 | 359 | 6 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 359 | 368 | 9 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 368 | 721 | 353 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 16.5 KB | 617 | 636 | 19 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 633 | 727 | 94 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 359 / 365 ms (min 308, max 365, IQR 46) |
| submit-to-dashboard | 634 / 687 ms (min 605, max 687, IQR 66) |
| LCP (hard load) | 400 / 412 ms (min 376, max 412, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 212 / 255 ms (min 180, max 255, IQR 30) |
| JS heap at end | 22 / 23 MB (min 21, max 23, IQR 1) |
| data bytes per run | 35 / 558 KB (min 12, max 558, IQR 533) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 462 / 526 ms (min 425, max 526, IQR 57) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 46 | 231 | 185 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 234 | 242 | 8 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 353 | 359 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 359 | 363 | 4 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 363 | 371 | 8 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 371 | 622 | 251 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 552 | 569 | 17 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 568 | 593 | 25 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 6,894 / 7,421 ms (min 6,764, max 7,421, IQR 506) |
| type-search | 1,810 / 1,962 ms (min 1,528, max 1,962, IQR 278) |
| filter-stage | 545 / 598 ms (min 507, max 598, IQR 6) |
| LCP (hard load) | 6,832 / 7,416 ms (min 6,776, max 7,416, IQR 416) |
| INP (max interaction, whole run) | 672 / 728 ms (min 520, max 728, IQR 168) |
| long tasks (whole run) | 4,924 / 5,614 ms (min 4,535, max 5,614, IQR 316) |
| JS heap at end | 325 / 330 MB (min 316, max 330, IQR 2) |
| data bytes per run | 509 / 10,734 KB (min 35, max 10,734, IQR 341) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 6,798 / 7,348 ms (min 6,674, max 7,348, IQR 522) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 75 | 88 | 13 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 88 | 92 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 94 | 99 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.0 KB | 99 | 103 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 103 | 127 | 24 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 122 | 4046 | 3924 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 2868 | 3116 | 248 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 3090 | 3096 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4068 | 4126 | 58 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 507.5 KB | 4069 | 6893 | 2824 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 802 / 823 ms (min 764, max 823, IQR 41) |
| type-search | 450 / 462 ms (min 437, max 462, IQR 4) |
| filter-stage | 322 / 339 ms (min 305, max 339, IQR 27) |
| LCP (hard load) | 820 / 844 ms (min 780, max 844, IQR 28) |
| INP (max interaction, whole run) | 32 / 48 ms (min 24, max 48, IQR 8) |
| long tasks (whole run) | 311 / 358 ms (min 274, max 358, IQR 6) |
| JS heap at end | 38 / 38 MB (min 38, max 38, IQR 0) |
| data bytes per run | 82 / 114 KB (min 65, max 114, IQR 17) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 721 / 730 ms (min 658, max 730, IQR 22) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 77 | 85 | 8 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 86 | 89 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 91 | 96 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 96 | 101 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 101 | 108 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 108 | 458 | 350 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 362 | 381 | 19 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 379 | 462 | 83 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 487 | 516 | 29 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 32.5 KB | 487 | 801 | 314 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 492 / 624 ms (min 467, max 624, IQR 25) |
| type-search | 428 / 454 ms (min 422, max 454, IQR 11) |
| filter-stage | 339 / 354 ms (min 309, max 354, IQR 25) |
| LCP (hard load) | 576 / 644 ms (min 552, max 644, IQR 12) |
| INP (max interaction, whole run) | 40 / 64 ms (min 40, max 64, IQR 8) |
| long tasks (whole run) | 212 / 256 ms (min 163, max 256, IQR 53) |
| JS heap at end | 29 / 29 MB (min 28, max 29, IQR 1) |
| data bytes per run | 54 / 578 KB (min 44, max 578, IQR 514) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 420 / 510 ms (min 397, max 510, IQR 26) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 78 | 85 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 86 | 90 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 92 | 98 | 6 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 98 | 103 | 5 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 103 | 110 | 7 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 110 | 346 | 236 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 276 | 297 | 21 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 295 | 318 | 23 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 366 | 395 | 29 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 19.6 KB | 366 | 492 | 126 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 833 / 894 ms (min 827, max 894, IQR 19) |
| consult-documents | 2,991 / 3,265 ms (min 2,883, max 3,265, IQR 62) |
| transmit-to-ce | 742 / 780 ms (min 680, max 780, IQR 67) |
| LCP (hard load) | 568 / 632 ms (min 552, max 632, IQR 20) |
| INP (max interaction, whole run) | 32 / 40 ms (min 24, max 40, IQR 8) |
| long tasks (whole run) | 0 / 57 ms (min 0, max 57, IQR 0) |
| JS heap at end | 29 / 67 MB (min 29, max 67, IQR 8) |
| data bytes per run | 1,691 / 10,724 KB (min 821, max 10,724, IQR 224) |
| data requests per run | 19 / 21  (min 18, max 21, IQR 0) |
| request critical path | 463 / 501 ms (min 455, max 501, IQR 9) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 56 | 57 | 1 |
| consult-documents | → | `GET /api/documents/031ba88d-4e83-dbc4-e6a7-621356e27d0d/download` | 200 | 1.0 MB | 105 | 120 | 15 |
| consult-documents | → | `GET /api/documents/0ef06de8-4884-153d-5b79-dc3d0f14df60/download` | 200 | 200.0 KB | 206 | 219 | 13 |
| consult-documents | → | `GET /api/documents/30d65b2b-f0dd-aebc-26cc-3fc65adf380b/download` | 200 | 200.0 KB | 288 | 303 | 15 |
| consult-documents | → | `GET /api/documents/ed0189b5-3732-d99c-9bff-ee232d54f102/download` | 200 | 200.0 KB | 2904 | 2918 | 14 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 71 | 78 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 78 | 83 | 5 |
| load-dao-detail | → | `POST action:directions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.3 KB | 84 | 90 | 6 |
| load-dao-detail | → | `POST action:divisions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.2 KB | 90 | 95 | 5 |
| load-dao-detail | → | `POST action:users @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.8 KB | 95 | 102 | 7 |
| load-dao-detail | → | `POST action:projects @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 102 | 475 | 373 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 363 | 410 | 47 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 62.5 KB | 407 | 495 | 88 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 520 | 569 | 49 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 828 | 829 | 1 |
| load-dao-detail | → | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 828 | 830 | 2 |
| transmit-to-ce | · | `POST action:projects/d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349` | 200 | 0.1 KB | 309 | 322 | 13 |
| transmit-to-ce | → | `POST action:projects @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 322 | 730 | 408 |
| transmit-to-ce | → | `POST action:notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.6 KB | 730 | 741 | 11 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 711 / 785 ms (min 699, max 785, IQR 58) |
| upload-document | 156 / 203 ms (min 150, max 203, IQR 16) |
| LCP (hard load) | 416 / 472 ms (min 404, max 472, IQR 56) |
| INP (max interaction, whole run) | 48 / 56 ms (min 32, max 56, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 20 / 20 MB (min 20, max 20, IQR 0) |
| data bytes per run | 26 / 36 KB (min 26, max 36, IQR 10) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 326 / 380 ms (min 310, max 380, IQR 53) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 75 | 83 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 84 | 88 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.3 KB | 90 | 96 | 6 |
| load-dao-detail | → | `POST action:divisions @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.3 KB | 95 | 100 | 5 |
| load-dao-detail | → | `POST action:users @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 1.3 KB | 100 | 107 | 7 |
| load-dao-detail | → | `POST action:projects @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.0 KB | 106 | 339 | 233 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 9.7 KB | 277 | 290 | 13 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 22.7 KB | 288 | 341 | 53 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 361 | 398 | 37 |
| load-dao-detail | → | `GET /api/documents/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.4 KB | 688 | 698 | 10 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 129 | 137 | 8 |

</details>
