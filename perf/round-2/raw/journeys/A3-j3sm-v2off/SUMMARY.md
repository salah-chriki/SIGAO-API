# Journey baseline — `A3-j3sm-v2off`

Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.
Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.

## J3 — SM

Runs: 5 ok, 0 failed.

| step | median / p95 |
|---|---|
| load-dao-detail | 566 / 588 ms (min 541, max 588, IQR 16) |
| consult-documents | 348 / 410 ms (min 270, max 410, IQR 17) |
| transmit-to-ce | 545 / 560 ms (min 542, max 560, IQR 3) |
| LCP (hard load) | 272 / 300 ms (min 252, max 300, IQR 24) |
| INP (max interaction, whole run) | 24 / 32 ms (min 24, max 32, IQR 0) |
| long tasks (whole run) | 0 / 0 ms (min 0, max 0, IQR 0) |
| JS heap at end | 15 / 15 MB (min 11, max 15, IQR 1) |
| data bytes per run | 1,630 / 9,501 KB (min 669, max 9,501, IQR 870) |
| data requests per run | 19 / 19  (min 18, max 19, IQR 0) |
| request critical path | 265 / 281 ms (min 226, max 281, IQR 22) |

<details><summary>Waterfall of the median run (rep 3): · first, → sequential, ∥ parallel</summary>

| step | | request | status | size | start | end | ms |
|---|---|---|---|---:|---:|---:|---:|
| consult-documents | · | `GET /api/documents/031ba88d-4e83-dbc4-e6a7-621356e27d0d/download` | 200 | 1.0 MB | 22 | 46 | 24 |
| consult-documents | → | `GET /api/documents/0ef06de8-4884-153d-5b79-dc3d0f14df60/download` | 200 | 200.0 KB | 122 | 136 | 14 |
| consult-documents | → | `GET /api/documents/30d65b2b-f0dd-aebc-26cc-3fc65adf380b/download` | 200 | 200.0 KB | 206 | 219 | 13 |
| consult-documents | → | `GET /api/documents/ed0189b5-3732-d99c-9bff-ee232d54f102/download` | 200 | 200.0 KB | 289 | 302 | 13 |
| load-dao-detail | · | `GET /api/auth/validate` | 200 | 0.5 KB | 73 | 82 | 9 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 83 | 88 | 5 |
| load-dao-detail | → | `POST action:directions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.3 KB | 90 | 123 | 33 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 102 | 125 | 23 |
| load-dao-detail | → | `POST action:divisions @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.2 KB | 103 | 126 | 23 |
| load-dao-detail | → | `POST action:users @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.8 KB | 126 | 157 | 31 |
| load-dao-detail | → | `POST action:projectMasters @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 146 | 164 | 18 |
| load-dao-detail | → | `POST action:notifications/my-notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.0 KB | 160 | 236 | 76 |
| load-dao-detail | → | `POST action:d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.0 KB | 219 | 254 | 35 |
| load-dao-detail | → | `GET /api/auth/password-status` | 200 | 0.2 KB | 556 | 562 | 6 |
| load-dao-detail | → | `GET /api/documents/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.6 KB | 557 | 563 | 6 |
| transmit-to-ce | · | `POST action:["projects/reference-check?kind=dao&reference=94139%2F2026&e @/dao/d3a6d36a-1f4d-55` | 200 | 0.1 KB | 437 | 444 | 7 |
| transmit-to-ce | → | `POST action:projects/d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349` | 200 | 0.1 KB | 500 | 514 | 14 |
| transmit-to-ce | → | `POST action:d3a6d36a-1f4d-55c0-33e6-4d61349692cf @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 1.1 KB | 514 | 533 | 19 |
| transmit-to-ce | → | `POST action:notifications @/dao/d3a6d36a-1f4d-55c0-33e6-4d61349692cf` | 200 | 0.5 KB | 531 | 542 | 11 |

</details>
