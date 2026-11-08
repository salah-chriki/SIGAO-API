# Stepped load test — `D4a-bench50-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 158.3 | 2 | 23 | 44 | 0 | 53 | 52 | 15 | 0.0 | 58.4 | 136.0 | 2.8 | 1.8 | 0.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 80 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 4 |
| download | 7 |
| kpis | 53 |
| my-notifications | 30 |
| password-status | 2 |
| pending-action-projects | 77 |
| project-full | 10 |
| projectMasters | 14 |
| recent-history | 4 |
| summary-facets | 35 |
| summary-page | 36 |
| users | 8 |
| validate | 6 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 84 / 119 (535, 0) |
| CE | 2 / 20 / 40 (3,151, 0) |
| SB | 2 / 22 / 43 (2,114, 0) |
| SM | 2 / 26 / 45 (3,203, 0) |
| SOR | 2 / 21 / 50 (2,093, 0) |
| ST | 2 / 22 / 39 (12,862, 0) |
| TP | 2 / 23 / 74 (2,159, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 52 (106) | 59 (69) | 55 (90) | 135 (67) | 65 (379) | 99 (67) |
| directions | 2 (52) | 3 (326) | 5 (217) | 3 (324) | 3 (214) | 3 (1361) | 3 (220) |
| divisions | 2 (52) | 2 (326) | 3 (217) | 3 (324) | 3 (214) | 2 (1361) | 3 (220) |
| documents-by-dao | 3 (14) | 4 (82) | 4 (60) | 3 (102) | 4 (68) | 5 (405) | 8 (71) |
| download | 4 (15) | 6 (103) | 5 (82) | 9 (143) | 6 (87) | – | 7 (93) |
| kpis | 53 (12) | – | – | – | – | – | – |
| my-notifications | 4 (52) | 18 (326) | 20 (217) | 51 (324) | 17 (214) | 24 (1363) | 18 (220) |
| password-status | 2 (92) | 2 (546) | 2 (365) | 2 (558) | 3 (361) | 3 (2345) | 3 (373) |
| pending-action-projects | 77 (12) | – | – | – | – | – | – |
| project-full | 5 (14) | 7 (82) | 9 (60) | 11 (102) | 11 (68) | 10 (405) | 10 (71) |
| projectMasters | 35 (52) | 9 (326) | 9 (217) | 15 (324) | 14 (214) | 11 (1363) | 12 (220) |
| recent-history | 4 (12) | – | – | – | – | – | – |
| summary-facets | 123 (26) | 26 (138) | 31 (88) | 25 (132) | 40 (79) | 31 (579) | 37 (82) |
| summary-page | 120 (26) | 26 (138) | 32 (88) | 26 (132) | 40 (79) | 32 (579) | 40 (82) |
| users | 24 (52) | 8 (326) | 9 (217) | 7 (324) | 9 (214) | 4 (1361) | 6 (220) |
| validate | 7 (52) | 7 (326) | 5 (217) | 7 (324) | 5 (214) | 6 (1361) | 8 (220) |