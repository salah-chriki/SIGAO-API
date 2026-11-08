# Stepped load test — `D3-bench50-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 158.1 | 2 | 23 | 48 | 0 | 54 | 57 | 16 | 0.0 | 58.7 | 144.6 | 3.0 | 2.2 | 0.3 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 86 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 4 |
| download | 5 |
| kpis | 54 |
| my-notifications | 29 |
| password-status | 2 |
| pending-action-projects | 82 |
| project-full | 10 |
| projectMasters | 19 |
| recent-history | 9 |
| summary-facets | 32 |
| summary-page | 35 |
| users | 7 |
| validate | 4 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 87 / 114 (525, 0) |
| CE | 2 / 20 / 39 (3,138, 0) |
| SB | 2 / 21 / 46 (2,104, 0) |
| SM | 2 / 27 / 47 (3,202, 0) |
| SOR | 2 / 22 / 45 (2,101, 0) |
| ST | 2 / 21 / 40 (12,858, 0) |
| TP | 2 / 23 / 80 (2,159, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 50 (104) | 63 (69) | 54 (90) | 125 (67) | 63 (381) | 103 (67) |
| directions | 3 (51) | 2 (324) | 3 (216) | 3 (324) | 2 (214) | 3 (1362) | 2 (220) |
| divisions | 2 (51) | 2 (324) | 2 (216) | 2 (324) | 2 (214) | 2 (1362) | 2 (220) |
| documents-by-dao | 2 (14) | 4 (82) | 4 (60) | 5 (101) | 3 (69) | 4 (401) | 8 (71) |
| download | 4 (15) | 5 (106) | 6 (82) | 5 (142) | 5 (90) | – | 6 (93) |
| kpis | 54 (11) | – | – | – | – | – | – |
| my-notifications | 8 (51) | 21 (324) | 20 (216) | 49 (324) | 22 (215) | 23 (1362) | 18 (220) |
| password-status | 2 (91) | 2 (544) | 2 (363) | 2 (558) | 2 (362) | 2 (2343) | 2 (373) |
| pending-action-projects | 82 (11) | – | – | – | – | – | – |
| project-full | 16 (14) | 7 (82) | 8 (60) | 15 (101) | 9 (69) | 10 (401) | 8 (71) |
| projectMasters | 81 (51) | 18 (324) | 19 (216) | 19 (324) | 22 (215) | 12 (1362) | 14 (220) |
| recent-history | 9 (11) | – | – | – | – | – | – |
| summary-facets | 127 (26) | 28 (138) | 27 (87) | 25 (133) | 39 (79) | 28 (580) | 30 (82) |
| summary-page | 125 (26) | 29 (138) | 30 (87) | 26 (133) | 41 (79) | 29 (580) | 35 (82) |
| users | 25 (51) | 8 (324) | 8 (216) | 7 (324) | 7 (214) | 4 (1362) | 4 (220) |
| validate | 6 (51) | 5 (324) | 4 (216) | 3 (324) | 3 (214) | 5 (1362) | 2 (220) |