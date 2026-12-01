# Journey baseline — `step2-off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 315 / 358 ms (min 313, max 358, IQR 38) |
| submit-to-dashboard | 4,467 / 4,786 ms (min 4,363, max 4,786, IQR 122) |
| LCP (hard load) | 396 / 404 ms (min 392, max 404, IQR 8) |
| INP (max interaction, whole run) | 16 / 16 ms (min 16, max 16, IQR 0) |
| long tasks (whole run) | 522 / 579 ms (min 517, max 579, IQR 6) |
| JS heap at end | 277 / 278 MB (min 275, max 278, IQR 2) |
| data bytes per run | 170 / 10,195 KB (min 36, max 10,195, IQR 9,858) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,060 / 4,347 ms (min 3,926, max 4,347, IQR 96) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 40 | 226 | 186 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 228 | 236 | 8 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 348 | 353 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 353 | 357 | 4 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 357 | 378 | 21 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 9.8 MB | 373 | 3998 | 3625 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 2984 | 3148 | 164 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 3126 | 3131 | 5 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 166.4 KB | 4010 | 4068 | 58 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4054 | 4207 | 153 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 307 / 355 ms (min 297, max 355, IQR 9) |
| submit-to-dashboard | 686 / 741 ms (min 667, max 741, IQR 17) |
| LCP (hard load) | 392 / 404 ms (min 388, max 404, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 609 / 669 ms (min 491, max 669, IQR 104) |
| JS heap at end | 32 / 33 MB (min 27, max 33, IQR 0) |
| data bytes per run | 65 / 82 KB (min 64, max 82, IQR 17) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 527 / 571 ms (min 494, max 571, IQR 27) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 40 | 223 | 183 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 224 | 230 | 6 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 333 | 339 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 339 | 343 | 4 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 343 | 349 | 6 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 349 | 671 | 322 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 582 | 596 | 14 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 595 | 674 | 79 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 308 / 360 ms (min 298, max 360, IQR 12) |
| submit-to-dashboard | 582 / 604 ms (min 573, max 604, IQR 17) |
| LCP (hard load) | 392 / 396 ms (min 380, max 396, IQR 16) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 180 / 202 ms (min 171, max 202, IQR 9) |
| JS heap at end | 23 / 23 MB (min 22, max 23, IQR 1) |
| data bytes per run | 547 / 558 KB (min 25, max 558, IQR 34) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 419 / 440 ms (min 410, max 440, IQR 17) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 43 | 225 | 182 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 228 | 236 | 8 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 338 | 344 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 344 | 349 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 349 | 356 | 7 |
| submit-to-dashboard | → | `POST action:projects @/dashboard` | 200 | 0.0 KB | 356 | 588 | 232 |
| submit-to-dashboard | ∥ | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 524 | 536 | 12 |
| submit-to-dashboard | ∥ | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 534 | 559 | 25 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 6,090 / 6,374 ms (min 6,065, max 6,374, IQR 180) |
| type-search | 1,446 / 1,567 ms (min 1,411, max 1,567, IQR 67) |
| filter-stage | 470 / 506 ms (min 456, max 506, IQR 36) |
| LCP (hard load) | 6,100 / 6,380 ms (min 6,064, max 6,380, IQR 172) |
| INP (max interaction, whole run) | 472 / 552 ms (min 456, max 552, IQR 8) |
| long tasks (whole run) | 4,189 / 4,611 ms (min 4,145, max 4,611, IQR 58) |
| JS heap at end | 325 / 330 MB (min 323, max 330, IQR 0) |
| data bytes per run | 707 / 10,535 KB (min 1, max 10,535, IQR 10,223) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 6,009 / 6,275 ms (min 5,984, max 6,275, IQR 171) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 64 | 74 | 10 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 75 | 78 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 80 | 84 | 4 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.0 KB | 84 | 88 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 88 | 109 | 21 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 105 | 3688 | 3583 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 198.7 KB | 2710 | 2824 | 114 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 2799 | 2804 | 5 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 3706 | 3753 | 47 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 507.5 KB | 3706 | 6090 | 2384 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 681 / 737 ms (min 634, max 737, IQR 55) |
| type-search | 437 / 453 ms (min 429, max 453, IQR 9) |
| filter-stage | 296 / 316 ms (min 289, max 316, IQR 16) |
| LCP (hard load) | 696 / 748 ms (min 660, max 748, IQR 44) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 239 / 267 ms (min 202, max 267, IQR 47) |
| JS heap at end | 38 / 38 MB (min 38, max 38, IQR 0) |
| data bytes per run | 114 / 114 KB (min 82, max 114, IQR 32) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 613 / 636 ms (min 574, max 636, IQR 23) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 62 | 67 | 5 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 67 | 71 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 72 | 76 | 4 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 76 | 80 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 80 | 85 | 5 |
| load-daos | → | `POST action:projects @/daos` | 200 | 0.0 KB | 85 | 404 | 319 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 16.5 KB | 323 | 339 | 16 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 335 | 407 | 72 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 427 | 456 | 29 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 427 | 670 | 243 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 438 / 549 ms (min 429, max 549, IQR 59) |
| type-search | 428 / 439 ms (min 414, max 439, IQR 11) |
| filter-stage | 300 / 331 ms (min 291, max 331, IQR 14) |
| LCP (hard load) | 504 / 564 ms (min 500, max 564, IQR 0) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 142 / 199 ms (min 137, max 199, IQR 20) |
| JS heap at end | 29 / 31 MB (min 28, max 31, IQR 0) |
| data bytes per run | 557 / 578 KB (min 44, max 578, IQR 522) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 382 / 487 ms (min 371, max 487, IQR 61) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 64 | 70 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 71 | 74 | 3 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 76 | 81 | 5 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 81 | 85 | 4 |
| load-daos | → | `POST action:users @/daos` | 200 | 0.0 KB | 85 | 90 | 5 |
| load-daos | → | `POST action:projects @/daos` | 200 | 523.3 KB | 90 | 308 | 218 |
| load-daos | ∥ | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 241 | 256 | 15 |
| load-daos | ∥ | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 255 | 276 | 21 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 325 | 351 | 26 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 325 | 433 | 108 |

</details>
