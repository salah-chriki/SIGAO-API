# Journey baseline — `step3-on`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 550 / 673 ms (min 545, max 673, IQR 8) |
| LCP (hard load) | 272 / 396 ms (min 264, max 396, IQR 4) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 16 / 16 MB (min 16, max 16, IQR 0) |
| data bytes per run | 4 / 4 KB (min 3, max 4, IQR 1) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 213 / 295 ms (min 187, max 295, IQR 6) |

<details><summary>Waterfall of the median run (rep 4): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 66 | 74 | 8 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 74 | 78 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.9 KB | 80 | 85 | 5 |
| load-dao-detail | → | `POST action:divisions @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 1.6 KB | 85 | 91 | 6 |
| load-dao-detail | → | `POST action:users @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.0 KB | 91 | 116 | 25 |
| load-dao-detail | → | `POST action:projectMasters @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.0 KB | 112 | 200 | 88 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.1 KB | 175 | 181 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 210 | 228 | 18 |
| load-dao-detail | → | `POST action:["1bd42f92-885d-907a-4774-e6b016ff0315"] @/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 1.0 KB | 210 | 234 | 24 |
| load-dao-detail | → | `GET /api/documents/dao/1bd42f92-885d-907a-4774-e6b016ff0315` | 200 | 0.5 KB | 541 | 550 | 9 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 537 / 590 ms (min 529, max 590, IQR 15) |
| consult-documents | 2,969 / 3,153 ms (min 2,835, max 3,153, IQR 187) |
| transmit-to-ce | 337 / 379 ms (min 332, max 379, IQR 18) |
| LCP (hard load) | 256 / 312 ms (min 248, max 312, IQR 4) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 8) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 10 / 13 MB (min 10, max 13, IQR 2) |
| data bytes per run | 1,631 / 10,726 KB (min 623, max 10,726, IQR 776) |
| data requests per run | 19 / 21  (min 18, max 21, IQR 0) |
| request critical path | 171 / 230 ms (min 167, max 230, IQR 13) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 47 | 48 | 1 |
| consult-documents | → | `GET /api/documents/031ba88d-4e83-dbc4-e6a7-621356e27d0d/download` | 200 | 1.0 MB | 82 | 98 | 16 |
| consult-documents | → | `GET /api/documents/0ef06de8-4884-153d-5b79-dc3d0f14df60/download` | 200 | 200.0 KB | 183 | 196 | 13 |
| consult-documents | → | `GET /api/documents/30d65b2b-f0dd-aebc-26cc-3fc65adf380b/download` | 200 | 200.0 KB | 282 | 297 | 15 |
| consult-documents | → | `GET /api/documents/ed0189b5-3732-d99c-9bff-ee232d54f102/download` | 200 | 200.0 KB | 2882 | 2896 | 14 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 68 | 75 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 77 | 80 | 3 |
| load-dao-detail | → | `POST action:directions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.3 KB | 82 | 89 | 7 |
| load-dao-detail | → | `POST action:divisions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.2 KB | 89 | 94 | 5 |
| load-dao-detail | → | `POST action:users @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.8 KB | 94 | 103 | 9 |
| load-dao-detail | → | `POST action:projectMasters @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 102 | 122 | 20 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 118 | 177 | 59 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 196 | 219 | 23 |
| load-dao-detail | → | `POST action:d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.0 KB | 196 | 223 | 27 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 533 | 536 | 3 |
| load-dao-detail | → | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 533 | 537 | 4 |
| transmit-to-ce | · | `POST action:projects/d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349` | 200 | 0.1 KB | 297 | 310 | 13 |
| transmit-to-ce | → | `POST action:d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.1 KB | 310 | 322 | 12 |
| transmit-to-ce | → | `POST action:notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 322 | 332 | 10 |

</details>
