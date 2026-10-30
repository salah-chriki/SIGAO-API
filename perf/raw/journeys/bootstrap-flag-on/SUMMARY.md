# Journey baseline — `bootstrap-flag-on`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 314 / 359 ms (min 308, max 359, IQR 9) |
| submit-to-dashboard | 5,020 / 5,238 ms (min 4,855, max 5,238, IQR 180) |
| LCP (hard load) | 404 / 408 ms (min 392, max 408, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 611 / 636 ms (min 572, max 636, IQR 42) |
| JS heap at end | 356 / 363 MB (min 351, max 363, IQR 9) |
| data bytes per run | 9,967 / 9,967 KB (min 1, max 9,967, IQR 1) |
| data requests per run | 5 / 5  (min 5, max 5, IQR 0) |
| request critical path | 4,612 / 4,811 ms (min 4,408, max 4,811, IQR 210) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.6 KB | 37 | 223 | 186 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 224 | 230 | 6 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 9.7 MB | 334 | 4512 | 4178 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 4525 | 4597 | 72 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 4582 | 4752 | 170 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 315 / 357 ms (min 302, max 357, IQR 42) |
| submit-to-dashboard | 779 / 834 ms (min 753, max 834, IQR 17) |
| LCP (hard load) | 400 / 412 ms (min 384, max 412, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 616 / 734 ms (min 560, max 734, IQR 113) |
| JS heap at end | 29 / 29 MB (min 28, max 29, IQR 0) |
| data bytes per run | 1 / 1 KB (min 1, max 1, IQR 0) |
| data requests per run | 3 / 3  (min 3, max 3, IQR 0) |
| request critical path | 606 / 666 ms (min 590, max 666, IQR 25) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 54 | 249 | 195 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 251 | 258 | 7 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 0.0 KB | 362 | 766 | 404 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 314 / 376 ms (min 303, max 376, IQR 8) |
| submit-to-dashboard | 634 / 688 ms (min 614, max 688, IQR 26) |
| LCP (hard load) | 404 / 428 ms (min 392, max 428, IQR 8) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 166 / 215 ms (min 164, max 215, IQR 21) |
| JS heap at end | 38 / 39 MB (min 38, max 39, IQR 1) |
| data bytes per run | 541 / 541 KB (min 1, max 541, IQR 540) |
| data requests per run | 3 / 3  (min 3, max 3, IQR 0) |
| request critical path | 476 / 514 ms (min 450, max 514, IQR 34) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.9 KB | 39 | 222 | 183 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 225 | 233 | 8 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 540.0 KB | 335 | 620 | 285 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 8,908 / 9,780 ms (min 8,602, max 9,780, IQR 123) |
| type-search | 1,631 / 1,813 ms (min 1,592, max 1,813, IQR 34) |
| filter-stage | 485 / 528 ms (min 419, max 528, IQR 46) |
| LCP (hard load) | 8,908 / 9,792 ms (min 8,604, max 9,792, IQR 124) |
| INP (max interaction, whole run) | 528 / 624 ms (min 528, max 624, IQR 16) |
| long tasks (whole run) | 4,280 / 4,590 ms (min 4,152, max 4,590, IQR 402) |
| JS heap at end | 262 / 263 MB (min 144, max 263, IQR 0) |
| data bytes per run | 9,965 / 10,466 KB (min 500, max 10,466, IQR 501) |
| data requests per run | 3 / 3  (min 3, max 3, IQR 0) |
| request critical path | 8,847 / 9,663 ms (min 8,538, max 9,663, IQR 127) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `POST action:<jwt>` | 200 | 9.7 MB | 69 | 4194 | 4125 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4211 | 4236 | 25 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 500.8 KB | 4211 | 8908 | 4697 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 1,077 / 1,101 ms (min 966, max 1,101, IQR 97) |
| type-search | 529 / 566 ms (min 501, max 566, IQR 39) |
| filter-stage | 297 / 317 ms (min 287, max 317, IQR 19) |
| LCP (hard load) | 1,088 / 1,112 ms (min 988, max 1,112, IQR 104) |
| INP (max interaction, whole run) | 56 / 88 ms (min 56, max 88, IQR 8) |
| long tasks (whole run) | 281 / 385 ms (min 232, max 385, IQR 67) |
| JS heap at end | 34 / 34 MB (min 34, max 34, IQR 0) |
| data bytes per run | 32 / 32 KB (min 0, max 32, IQR 32) |
| data requests per run | 3 / 3  (min 3, max 3, IQR 0) |
| request critical path | 974 / 1,024 ms (min 880, max 1,024, IQR 101) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `POST action:<jwt>` | 200 | 0.0 KB | 76 | 582 | 506 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 611 | 640 | 29 |
| load-daos | → | `POST action:projects/summary @/daos` | 200 | 32.1 KB | 611 | 1100 | 489 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 752 / 784 ms (min 646, max 784, IQR 66) |
| type-search | 482 / 486 ms (min 453, max 486, IQR 5) |
| filter-stage | 307 / 637 ms (min 298, max 637, IQR 27) |
| LCP (hard load) | 764 / 804 ms (min 660, max 804, IQR 72) |
| INP (max interaction, whole run) | 48 / 80 ms (min 40, max 80, IQR 16) |
| long tasks (whole run) | 170 / 191 ms (min 145, max 191, IQR 4) |
| JS heap at end | 26 / 27 MB (min 26, max 27, IQR 0) |
| data bytes per run | 19 / 559 KB (min 0, max 559, IQR 521) |
| data requests per run | 3 / 3  (min 3, max 3, IQR 0) |
| request critical path | 632 / 674 ms (min 584, max 674, IQR 29) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `POST action:<jwt>` | 200 | 0.0 KB | 81 | 393 | 312 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 415 | 446 | 31 |
| load-daos | ∥ | `POST action:projects/summary @/daos` | 200 | 0.0 KB | 415 | 755 | 340 |

</details>
