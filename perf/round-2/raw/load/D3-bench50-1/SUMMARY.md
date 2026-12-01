# Stepped load test — `D3-bench50-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.6 | 2 | 23 | 47 | 0 | 51 | 55 | 13 | 0.0 | 61.7 | 146.8 | 2.9 | 2.3 | 0.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 80 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 3 |
| download | 5 |
| kpis | 47 |
| my-notifications | 31 |
| password-status | 2 |
| pending-action-projects | 57 |
| project-full | 10 |
| projectMasters | 20 |
| recent-history | 2 |
| summary-facets | 33 |
| summary-page | 34 |
| users | 8 |
| validate | 6 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 90 / 127 (525, 0) |
| CE | 2 / 22 / 40 (3,134, 0) |
| SB | 2 / 21 / 45 (2,084, 0) |
| SM | 2 / 27 / 47 (3,175, 0) |
| SOR | 2 / 22 / 48 (2,093, 0) |
| ST | 2 / 21 / 38 (12,828, 0) |
| TP | 2 / 21 / 72 (2,157, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 49 (106) | 68 (69) | 50 (92) | 133 (67) | 69 (379) | 103 (68) |
| directions | 3 (51) | 3 (324) | 3 (214) | 2 (322) | 3 (214) | 3 (1358) | 3 (220) |
| divisions | 2 (51) | 2 (324) | 2 (214) | 2 (322) | 2 (214) | 2 (1358) | 2 (220) |
| documents-by-dao | 2 (14) | 3 (82) | 6 (58) | 4 (100) | 4 (68) | 3 (401) | 8 (71) |
| download | 11 (15) | 6 (106) | 5 (82) | 5 (139) | 5 (87) | – | 4 (93) |
| kpis | 47 (11) | – | – | – | – | – | – |
| my-notifications | 9 (51) | 20 (324) | 22 (214) | 50 (322) | 23 (214) | 24 (1358) | 16 (220) |
| password-status | 3 (91) | 2 (542) | 2 (359) | 2 (552) | 2 (361) | 2 (2339) | 2 (372) |
| pending-action-projects | 57 (11) | – | – | – | – | – | – |
| project-full | 14 (14) | 9 (82) | 20 (58) | 12 (100) | 8 (68) | 10 (401) | 8 (71) |
| projectMasters | 83 (51) | 19 (324) | 19 (214) | 20 (322) | 23 (214) | 13 (1358) | 16 (220) |
| recent-history | 2 (11) | – | – | – | – | – | – |
| summary-facets | 145 (26) | 28 (136) | 24 (87) | 25 (130) | 31 (79) | 29 (580) | 32 (81) |
| summary-page | 125 (26) | 30 (136) | 28 (87) | 27 (130) | 32 (79) | 30 (580) | 34 (81) |
| users | 19 (51) | 8 (324) | 7 (214) | 6 (322) | 8 (214) | 4 (1358) | 4 (220) |
| validate | 5 (51) | 6 (324) | 6 (214) | 4 (322) | 6 (214) | 6 (1358) | 4 (220) |