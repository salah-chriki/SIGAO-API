# Stepped load test — `D4a-bench50-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.7 | 2 | 24 | 49 | 0 | 54 | 54 | 19 | 0.0 | 67.0 | 151.1 | 2.8 | 2.8 | 0.3 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 89 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 5 |
| download | 6 |
| kpis | 54 |
| my-notifications | 32 |
| password-status | 2 |
| pending-action-projects | 77 |
| project-full | 13 |
| projectMasters | 13 |
| recent-history | 2 |
| summary-facets | 35 |
| summary-page | 37 |
| users | 8 |
| validate | 5 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 98 / 167 (525, 0) |
| CE | 2 / 22 / 42 (3,136, 0) |
| SB | 2 / 24 / 46 (2,104, 0) |
| SM | 2 / 28 / 54 (3,169, 0) |
| SOR | 2 / 20 / 43 (2,101, 0) |
| ST | 2 / 22 / 41 (12,838, 0) |
| TP | 2 / 23 / 81 (2,151, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 57 (105) | 57 (69) | 63 (90) | 133 (68) | 71 (376) | 104 (66) |
| directions | 2 (51) | 3 (324) | 3 (216) | 3 (321) | 2 (215) | 3 (1359) | 2 (219) |
| divisions | 4 (51) | 2 (324) | 2 (216) | 2 (321) | 2 (215) | 2 (1359) | 2 (219) |
| documents-by-dao | 3 (14) | 4 (82) | 7 (59) | 11 (100) | 5 (68) | 4 (401) | 5 (71) |
| download | 5 (15) | 8 (106) | 5 (82) | 6 (139) | 6 (87) | – | 7 (93) |
| kpis | 54 (11) | – | – | – | – | – | – |
| my-notifications | 4 (51) | 20 (324) | 23 (216) | 58 (321) | 18 (215) | 24 (1359) | 19 (219) |
| password-status | 3 (91) | 2 (543) | 2 (363) | 2 (552) | 2 (362) | 2 (2342) | 2 (372) |
| pending-action-projects | 77 (11) | – | – | – | – | – | – |
| project-full | 16 (14) | 14 (82) | 18 (59) | 17 (100) | 22 (68) | 12 (401) | 8 (71) |
| projectMasters | 51 (51) | 12 (324) | 10 (216) | 13 (321) | 12 (215) | 10 (1359) | 11 (219) |
| recent-history | 2 (11) | – | – | – | – | – | – |
| summary-facets | 172 (26) | 31 (137) | 32 (88) | 26 (131) | 37 (79) | 31 (582) | 40 (82) |
| summary-page | 174 (26) | 30 (137) | 33 (88) | 29 (131) | 33 (79) | 34 (582) | 46 (82) |
| users | 22 (51) | 8 (324) | 8 (216) | 8 (321) | 8 (215) | 4 (1359) | 5 (219) |
| validate | 2 (51) | 5 (324) | 6 (216) | 3 (321) | 6 (215) | 4 (1359) | 8 (219) |