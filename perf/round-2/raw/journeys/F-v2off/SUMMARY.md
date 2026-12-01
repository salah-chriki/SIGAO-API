# Journey baseline — `F-v2off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J1 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 54 / 62 ms (min 49, max 62, IQR 3) |
| submit-to-dashboard | 853 / 941 ms (min 807, max 941, IQR 11) |
| LCP (hard load) | 88 / 100 ms (min 80, max 100, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 18 / 19 MB (min 17, max 19, IQR 2) |
| data bytes per run | 297 / 298 KB (min 266, max 298, IQR 31) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 490 / 607 ms (min 470, max 607, IQR 62) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.5 KB | 49 | 267 | 218 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 269 | 276 | 7 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.9 KB | 393 | 400 | 7 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 1.6 KB | 400 | 405 | 5 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 31.9 KB | 405 | 428 | 23 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 423 | 487 | 64 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 0.1 KB | 462 | 470 | 8 |
| submit-to-dashboard | → | `POST action:projects/kpis @/dashboard` | 200 | 0.0 KB | 503 | 570 | 67 |
| submit-to-dashboard | → | `POST action:projects/recent-history @/dashboard` | 200 | 0.9 KB | 551 | 558 | 7 |
| submit-to-dashboard | → | `POST action:projects/pending-action-projects @/dashboard` | 200 | 262.9 KB | 558 | 656 | 98 |

</details>

## J1 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 51 / 59 ms (min 48, max 59, IQR 9) |
| submit-to-dashboard | 587 / 776 ms (min 542, max 776, IQR 61) |
| LCP (hard load) | 84 / 96 ms (min 80, max 96, IQR 12) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 254 / 403 ms (min 250, max 403, IQR 12) |
| JS heap at end | 27 / 28 MB (min 23, max 28, IQR 1) |
| data bytes per run | 19 / 81 KB (min 2, max 81, IQR 62) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 413 / 555 ms (min 378, max 555, IQR 56) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 44 | 231 | 187 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 234 | 240 | 6 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 0.0 KB | 352 | 484 | 132 |
| submit-to-dashboard | ∥ | `POST action:directions @/dashboard` | 200 | 0.0 KB | 452 | 458 | 6 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.2 KB | 458 | 467 | 9 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.8 KB | 467 | 485 | 18 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 16.5 KB | 485 | 500 | 15 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 62.5 KB | 496 | 551 | 55 |

</details>

## J1 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-login | 52 / 56 ms (min 48, max 56, IQR 4) |
| submit-to-dashboard | 496 / 519 ms (min 465, max 519, IQR 20) |
| LCP (hard load) | 92 / 92 ms (min 76, max 92, IQR 4) |
| INP (max interaction, whole run) | 16 / 24 ms (min 16, max 24, IQR 0) |
| long tasks (whole run) | 179 / 196 ms (min 166, max 196, IQR 20) |
| JS heap at end | 20 / 20 MB (min 20, max 20, IQR 0) |
| data bytes per run | 25 / 118 KB (min 12, max 118, IQR 83) |
| data requests per run | 8 / 8  (min 8, max 8, IQR 0) |
| request critical path | 327 / 348 ms (min 316, max 348, IQR 10) |

<details><summary>Waterfall of the median run (rep 1): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| submit-to-dashboard | · | `POST /api/auth/login` | 200 | 0.7 KB | 49 | 244 | 195 |
| submit-to-dashboard | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 248 | 255 | 7 |
| submit-to-dashboard | → | `POST action:projects/dashboard-projects @/dashboard` | 200 | 0.0 KB | 356 | 426 | 70 |
| submit-to-dashboard | → | `POST action:directions @/dashboard` | 200 | 0.3 KB | 407 | 412 | 5 |
| submit-to-dashboard | → | `POST action:divisions @/dashboard` | 200 | 0.3 KB | 412 | 426 | 14 |
| submit-to-dashboard | → | `POST action:users @/dashboard` | 200 | 1.3 KB | 426 | 435 | 9 |
| submit-to-dashboard | → | `POST action:projectMasters @/dashboard` | 200 | 0.0 KB | 435 | 444 | 9 |
| submit-to-dashboard | → | `POST action:notifications/my-notifications @/dashboard` | 200 | 22.7 KB | 444 | 463 | 19 |

</details>

## J2 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 385 / 794 ms (min 374, max 794, IQR 229) |
| type-search | 688 / 752 ms (min 678, max 752, IQR 51) |
| filter-stage | 434 / 496 ms (min 350, max 496, IQR 99) |
| open-project-filter | 270 / 321 ms (min 192, max 321, IQR 55) |
| LCP (hard load) | 344 / 688 ms (min 332, max 688, IQR 208) |
| INP (max interaction, whole run) | 56 / 56 ms (min 40, max 56, IQR 0) |
| long tasks (whole run) | 993 / 1,077 ms (min 551, max 1,077, IQR 276) |
| JS heap at end | 51 / 76 MB (min 51, max 76, IQR 0) |
| data bytes per run | 11 / 98 KB (min 6, max 98, IQR 58) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 371 / 741 ms (min 339, max 741, IQR 110) |

| click → content painted | n | median / p95 |
|---|---:|---|
| interaction, max | 5 | 56 / 56 ms (min 40, max 56, IQR 0) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.4 KB | 66 | 72 | 6 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 73 | 77 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.9 KB | 79 | 94 | 15 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 91 | 119 | 28 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 1.6 KB | 94 | 119 | 25 |
| load-daos | → | `POST action:users @/daos` | 200 | 31.9 KB | 119 | 152 | 33 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 147 | 246 | 99 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 0.1 KB | 217 | 223 | 6 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 3.0 KB | 223 | 293 | 70 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 54.9 KB | 293 | 384 | 91 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 2.8 KB | 342 | 495 | 153 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.4 KB | 590 | 687 | 97 |

</details>

## J2 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 348 / 368 ms (min 297, max 368, IQR 30) |
| type-search | 634 / 642 ms (min 614, max 642, IQR 11) |
| filter-stage | 338 / 353 ms (min 304, max 353, IQR 17) |
| open-project-filter | 108 / 111 ms (min 89, max 111, IQR 7) |
| LCP (hard load) | 360 / 388 ms (min 304, max 388, IQR 44) |
| INP (max interaction, whole run) | 64 / 72 ms (min 56, max 72, IQR 8) |
| long tasks (whole run) | 55 / 60 ms (min 0, max 60, IQR 1) |
| JS heap at end | 17 / 19 MB (min 17, max 19, IQR 0) |
| data bytes per run | 76 / 92 KB (min 13, max 92, IQR 63) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 277 / 329 ms (min 262, max 329, IQR 23) |

| click → content painted | n | median / p95 |
|---|---:|---|
| interaction, max | 5 | 64 / 72 ms (min 56, max 72, IQR 8) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 98 | 105 | 7 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 106 | 112 | 6 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 114 | 172 | 58 |
| load-daos | ∥ | `GET /api/auth/password-status` | 200 | 0.2 KB | 132 | 172 | 40 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.2 KB | 167 | 186 | 19 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.8 KB | 178 | 196 | 18 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 0.0 KB | 196 | 215 | 19 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 62.5 KB | 211 | 298 | 87 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.4 KB | 275 | 307 | 32 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 4.9 KB | 307 | 347 | 40 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=VALIDATION_SM&projectMaster=all&p` | 200 | 0.8 KB | 324 | 353 | 29 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 2.5 KB | 599 | 629 | 30 |

</details>

## J2 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-daos | 248 / 305 ms (min 223, max 305, IQR 23) |
| type-search | 613 / 632 ms (min 600, max 632, IQR 11) |
| filter-stage | 336 / 354 ms (min 324, max 354, IQR 10) |
| open-project-filter | 56 / 73 ms (min 47, max 73, IQR 7) |
| LCP (hard load) | 252 / 312 ms (min 228, max 312, IQR 20) |
| INP (max interaction, whole run) | 48 / 56 ms (min 40, max 56, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 13 / 14 MB (min 13, max 14, IQR 0) |
| data bytes per run | 9 / 41 KB (min 8, max 41, IQR 23) |
| data requests per run | 12 / 12  (min 12, max 12, IQR 0) |
| request critical path | 222 / 250 ms (min 209, max 250, IQR 18) |

| click → content painted | n | median / p95 |
|---|---:|---|
| interaction, max | 5 | 40 / 48 ms (min 32, max 48, IQR 8) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-daos | · | `GET /api/auth/validate` | 200 | 0.5 KB | 81 | 89 | 8 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 90 | 94 | 4 |
| load-daos | → | `POST action:directions @/daos` | 200 | 0.3 KB | 96 | 135 | 39 |
| load-daos | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 110 | 135 | 25 |
| load-daos | → | `POST action:divisions @/daos` | 200 | 0.3 KB | 132 | 147 | 15 |
| load-daos | → | `POST action:users @/daos` | 200 | 1.3 KB | 141 | 159 | 18 |
| load-daos | → | `POST action:projectMasters @/daos` | 200 | 9.7 KB | 159 | 171 | 12 |
| load-daos | → | `POST action:notifications/my-notifications @/daos` | 200 | 22.7 KB | 169 | 198 | 29 |
| load-daos | → | `POST action:projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20 @/d` | 200 | 2.3 KB | 188 | 212 | 24 |
| load-daos | → | `POST action:projects/summary/facets @/daos` | 200 | 3.0 KB | 212 | 247 | 35 |
| filter-stage | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=e8077368-bfdd-2` | 200 | 0.1 KB | 301 | 324 | 23 |
| type-search | · | `POST action:projects/summary?search=lab&directionId=all&stage=all&projectMaster=all&page=1&page` | 200 | 1.3 KB | 593 | 614 | 21 |

</details>

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 535 / 572 ms (min 502, max 572, IQR 13) |
| LCP (hard load) | 248 / 292 ms (min 216, max 292, IQR 16) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 17 / 17 MB (min 16, max 17, IQR 0) |
| data bytes per run | 203 / 235 KB (min 203, max 235, IQR 0) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 217 / 245 ms (min 168, max 245, IQR 9) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 62 | 67 | 5 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 68 | 71 | 3 |
| load-dao-detail | → | `POST action:directions @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.9 KB | 72 | 103 | 31 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 82 | 104 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 1.6 KB | 101 | 121 | 20 |
| load-dao-detail | → | `POST action:users @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.0 KB | 113 | 142 | 29 |
| load-dao-detail | → | `POST action:projectMasters @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 198.7 KB | 142 | 243 | 101 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.1 KB | 204 | 209 | 5 |
| load-dao-detail | ∥ | `POST action:["1bd42f92-885d-907a-4774-e6b016ff0315"] @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 1.0 KB | 209 | 239 | 30 |
| load-dao-detail | → | `GET /api/documents/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.5 KB | 526 | 534 | 8 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 559 / 608 ms (min 510, max 608, IQR 45) |
| consult-documents | 355 / 404 ms (min 242, max 404, IQR 21) |
| transmit-to-ce | 553 / 593 ms (min 544, max 593, IQR 7) |
| LCP (hard load) | 260 / 320 ms (min 220, max 320, IQR 52) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 13 / 14 MB (min 11, max 14, IQR 1) |
| data bytes per run | 1,693 / 9,485 KB (min 685, max 9,485, IQR 886) |
| data requests per run | 19 / 19  (min 18, max 19, IQR 0) |
| request critical path | 226 / 284 ms (min 183, max 284, IQR 49) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/06d6157d-6f60-beec-4a9e-679a47483f11/download` | 200 | 1.0 MB | 23 | 34 | 11 |
| consult-documents | → | `GET /api/documents/15952bda-58e1-4a42-4f01-eb2b4c1895d5/download` | 200 | 200.0 KB | 120 | 133 | 13 |
| consult-documents | → | `GET /api/documents/a37ba354-9aba-335f-e8bc-1d810f5f041d/download` | 200 | 200.0 KB | 203 | 217 | 14 |
| consult-documents | → | `GET /api/documents/c353f9d0-9c6b-064f-e1d8-ff6da4d20a22/download` | 200 | 200.0 KB | 303 | 318 | 15 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 74 | 81 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 83 | 87 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.3 KB | 89 | 123 | 34 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 101 | 123 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.2 KB | 120 | 131 | 11 |
| load-dao-detail | → | `POST action:users @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.8 KB | 130 | 153 | 23 |
| load-dao-detail | → | `POST action:projectMasters @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 16.5 KB | 153 | 168 | 15 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 62.5 KB | 168 | 232 | 64 |
| load-dao-detail | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.0 KB | 215 | 250 | 35 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 553 | 558 | 5 |
| load-dao-detail | → | `GET /api/documents/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.6 KB | 553 | 559 | 6 |
| transmit-to-ce | · | `POST action:["projects/reference-check?kind=dao&reference=72928%2F2026&e @/dao/285083cd-5307-7f` | 200 | 0.1 KB | 447 | 453 | 6 |
| transmit-to-ce | → | `POST action:projects/285083cd-5307-7fc7-d315-315e6273f85f @/dao/285083cd-5307-7fc7-d315-315e627` | 200 | 0.1 KB | 505 | 522 | 17 |
| transmit-to-ce | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.1 KB | 522 | 541 | 19 |
| transmit-to-ce | → | `POST action:notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.5 KB | 541 | 553 | 12 |

</details>

## J4 — ST

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 540 / 596 ms (min 531, max 596, IQR 16) |
| upload-document | 152 / 193 ms (min 128, max 193, IQR 34) |
| LCP (hard load) | 208 / 268 ms (min 200, max 268, IQR 12) |
| INP (max interaction, whole run) | 32 / 56 ms (min 32, max 56, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 15 / 18 MB (min 14, max 18, IQR 1) |
| data bytes per run | 27 / 27 KB (min 14, max 27, IQR 13) |
| data requests per run | 11 / 11  (min 11, max 11, IQR 0) |
| request critical path | 189 / 224 ms (min 178, max 224, IQR 20) |

<details><summary>Waterfall of the median run (rep 5): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 66 | 74 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 74 | 78 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.3 KB | 79 | 112 | 33 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 90 | 112 | 22 |
| load-dao-detail | → | `POST action:divisions @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.3 KB | 109 | 119 | 10 |
| load-dao-detail | → | `POST action:users @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 1.3 KB | 119 | 146 | 27 |
| load-dao-detail | → | `POST action:projectMasters @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.0 KB | 146 | 157 | 11 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 22.7 KB | 156 | 182 | 26 |
| load-dao-detail | → | `POST action:e57c1920-d74f-3771-8383-df3261cdaf81 @/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 1.0 KB | 173 | 200 | 27 |
| load-dao-detail | → | `GET /api/documents/dao/e57c1920-d74f-3771-8383-df3261cdaf81` | 200 | 0.4 KB | 524 | 534 | 10 |
| upload-document | · | `POST /api/documents/upload` | 201 | 0.6 KB | 108 | 116 | 8 |

</details>
