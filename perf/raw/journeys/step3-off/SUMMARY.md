# Journey baseline — `step3-off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J3 — ADMIN

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 4,558 / 5,110 ms (min 4,428, max 5,110, IQR 167) |
| LCP (hard load) | 4,292 / 4,848 ms (min 4,164, max 4,848, IQR 188) |
| INP (max interaction, whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| long tasks (whole run) | 500 / 629 ms (min 448, max 629, IQR 24) |
| JS heap at end | 88 / 263 MB (min 88, max 263, IQR 0) |
| data bytes per run | 202 / 10,028 KB (min 35, max 10,028, IQR 32) |
| data requests per run | 10 / 10  (min 10, max 10, IQR 0) |
| request critical path | 4,216 / 4,742 ms (min 4,082, max 4,742, IQR 169) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.4 KB | 70 | 77 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 78 | 82 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.9 KB | 84 | 90 | 6 |
| load-dao-detail | → | `POST action:divisions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.6 KB | 90 | 95 | 5 |
| load-dao-detail | → | `POST action:users @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 31.9 KB | 95 | 120 | 25 |
| load-dao-detail | → | `POST action:projects @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 115 | 4233 | 4118 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 3030 | 3199 | 169 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 3166 | 3172 | 6 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.1 KB | 4251 | 4299 | 48 |
| load-dao-detail | → | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 4554 | 4557 | 3 |

</details>

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 774 / 822 ms (min 767, max 822, IQR 16) |
| consult-documents | 2,974 / 3,278 ms (min 2,911, max 3,278, IQR 76) |
| transmit-to-ce | 688 / 767 ms (min 671, max 767, IQR 35) |
| LCP (hard load) | 508 / 564 ms (min 500, max 564, IQR 20) |
| INP (max interaction, whole run) | 24 / 40 ms (min 24, max 40, IQR 0) |
| long tasks (whole run) | 0 / 57 ms (min 0, max 57, IQR 0) |
| JS heap at end | 29 / 67 MB (min 23, max 67, IQR 0) |
| data bytes per run | 1,691 / 10,724 KB (min 667, max 10,724, IQR 841) |
| data requests per run | 19 / 21  (min 18, max 21, IQR 0) |
| request critical path | 430 / 462 ms (min 410, max 462, IQR 45) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 56 | 57 | 1 |
| consult-documents | → | `GET /api/documents/031ba88d-4e83-dbc4-e6a7-621356e27d0d/download` | 200 | 1.0 MB | 104 | 120 | 16 |
| consult-documents | → | `GET /api/documents/0ef06de8-4884-153d-5b79-dc3d0f14df60/download` | 200 | 200.0 KB | 205 | 220 | 15 |
| consult-documents | → | `GET /api/documents/30d65b2b-f0dd-aebc-26cc-3fc65adf380b/download` | 200 | 200.0 KB | 287 | 302 | 15 |
| consult-documents | → | `GET /api/documents/ed0189b5-3732-d99c-9bff-ee232d54f102/download` | 200 | 200.0 KB | 2887 | 2901 | 14 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 67 | 74 | 7 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 74 | 78 | 4 |
| load-dao-detail | → | `POST action:directions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.3 KB | 79 | 83 | 4 |
| load-dao-detail | → | `POST action:divisions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.2 KB | 83 | 87 | 4 |
| load-dao-detail | → | `POST action:users @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.8 KB | 87 | 93 | 6 |
| load-dao-detail | → | `POST action:projects @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 93 | 439 | 346 |
| load-dao-detail | ∥ | `POST action:projectMasters @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 353 | 370 | 17 |
| load-dao-detail | ∥ | `POST action:notifications/my-notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 62.5 KB | 366 | 442 | 76 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 466 | 501 | 35 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 769 | 771 | 2 |
| load-dao-detail | → | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 769 | 771 | 2 |
| transmit-to-ce | · | `POST action:projects/d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349` | 200 | 0.1 KB | 295 | 308 | 13 |
| transmit-to-ce | → | `POST action:projects @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 308 | 654 | 346 |
| transmit-to-ce | → | `POST action:notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.6 KB | 654 | 671 | 17 |

</details>
