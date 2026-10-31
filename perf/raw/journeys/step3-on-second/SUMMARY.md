# Journey baseline — `step3-on-second`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 554 / 626 ms (min 542, max 626, IQR 29) |
| LCP (hard load) | 276 / 344 ms (min 252, max 344, IQR 24) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 16 / 17 MB (min 16, max 17, IQR 0) |
| data bytes per run | 4 / 36 KB (min 4, max 36, IQR 0) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 211 / 272 ms (min 185, max 272, IQR 22) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 67 | 74 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 75 | 79 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.9 KB | 81 | 87 | 6 |
| load-dao-detail | → | `POST action:divisions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.6 KB | 87 | 94 | 7 |
| load-dao-detail | → | `POST action:users @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.0 KB | 93 | 117 | 24 |
| load-dao-detail | → | `POST action:projectMasters @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.0 KB | 112 | 209 | 97 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.1 KB | 183 | 190 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 220 | 240 | 20 |
| load-dao-detail | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.0 KB | 220 | 262 | 42 |
| load-dao-detail | → | `GET /api/documents/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.5 KB | 550 | 554 | 4 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 532 / 576 ms (min 515, max 576, IQR 14) |
| consult-documents | 3,045 / 3,227 ms (min 2,874, max 3,227, IQR 97) |
| transmit-to-ce | 367 / 405 ms (min 333, max 405, IQR 63) |
| LCP (hard load) | 248 / 300 ms (min 224, max 300, IQR 16) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 13 / 14 MB (min 10, max 14, IQR 2) |
| data bytes per run | 1,631 / 10,663 KB (min 669, max 10,663, IQR 841) |
| data requests per run | 19 / 21  (min 18, max 21, IQR 0) |
| request critical path | 164 / 208 ms (min 151, max 208, IQR 21) |

<details><summary>Waterfall of the median run (rep 2): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.5 KB | 58 | 60 | 2 |
| consult-documents | → | `GET /api/documents/06d6157d-6f60-beec-4a9e-679a47483f11/download` | 200 | 1.0 MB | 104 | 118 | 14 |
| consult-documents | → | `GET /api/documents/15952bda-58e1-4a42-4f01-eb2b4c1895d5/download` | 200 | 200.0 KB | 254 | 268 | 14 |
| consult-documents | → | `GET /api/documents/a37ba354-9aba-335f-e8bc-1d810f5f041d/download` | 200 | 200.0 KB | 386 | 401 | 15 |
| consult-documents | → | `GET /api/documents/c353f9d0-9c6b-064f-e1d8-ff6da4d20a22/download` | 200 | 200.0 KB | 3001 | 3018 | 17 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 63 | 69 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 71 | 74 | 3 |
| load-dao-detail | → | `POST action:directions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.3 KB | 76 | 81 | 5 |
| load-dao-detail | → | `POST action:divisions @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.2 KB | 81 | 85 | 4 |
| load-dao-detail | → | `POST action:users @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.8 KB | 85 | 91 | 6 |
| load-dao-detail | → | `POST action:projectMasters @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 16.5 KB | 91 | 105 | 14 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 62.5 KB | 102 | 161 | 59 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 181 | 203 | 22 |
| load-dao-detail | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.0 KB | 181 | 209 | 28 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 527 | 531 | 4 |
| load-dao-detail | → | `GET /api/documents/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.5 KB | 528 | 531 | 3 |
| transmit-to-ce | · | `POST action:projects/285083cd-5307-7fc7-d315-315e6273f85f @/dao/285083cd-5307-7fc7-d315-315e627` | 200 | 0.1 KB | 299 | 312 | 13 |
| transmit-to-ce | → | `POST action:["285083cd-5307-7fc7-d315-315e6273f85f"] @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 1.1 KB | 312 | 323 | 11 |
| transmit-to-ce | → | `POST action:notifications @/dao/285083cd-5307-7fc7-d315-315e6273f85f` | 200 | 0.5 KB | 323 | 332 | 9 |

</details>
