# Stepped load test — `bench50-3`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.2 | 2 | 24 | 51 | 0 | 56 | 59 | 15 | 0.0 | 62.4 | 149.4 | 2.8 | 2.3 | 0.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 93 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 4 |
| download | 6 |
| kpis | 43 |
| my-notifications | 32 |
| password-status | 2 |
| pending-action-projects | 95 |
| project-full | 9 |
| projectMasters | 21 |
| recent-history | 212 |
| summary-facets | 34 |
| summary-page | 37 |
| users | 8 |
| validate | 6 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 103 / 158 (525, 0) |
| CE | 2 / 23 / 43 (3,126, 0) |
| SB | 2 / 22 / 44 (2,094, 0) |
| SM | 2 / 29 / 47 (3,175, 0) |
| SOR | 2 / 23 / 45 (2,081, 0) |
| ST | 2 / 23 / 41 (12,790, 0) |
| TP | 2 / 22 / 83 (2,144, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 55 (105) | 59 (69) | 56 (89) | 143 (68) | 72 (375) | 106 (68) |
| directions | 2 (51) | 3 (323) | 2 (215) | 3 (321) | 3 (213) | 3 (1354) | 3 (219) |
| divisions | 2 (51) | 2 (323) | 2 (215) | 3 (321) | 3 (213) | 2 (1354) | 2 (219) |
| documents-by-dao | 4 (14) | 6 (82) | 7 (58) | 3 (102) | 14 (67) | 3 (400) | 10 (70) |
| download | 5 (15) | 5 (106) | 6 (82) | 7 (143) | 5 (87) | – | 6 (90) |
| kpis | 43 (11) | – | – | – | – | – | – |
| my-notifications | 9 (51) | 21 (323) | 22 (215) | 50 (321) | 20 (213) | 26 (1354) | 18 (219) |
| password-status | 2 (91) | 2 (541) | 2 (361) | 2 (553) | 2 (358) | 2 (2333) | 2 (370) |
| pending-action-projects | 95 (11) | – | – | – | – | – | – |
| project-full | 8 (14) | 7 (82) | 7 (58) | 16 (102) | 7 (67) | 9 (400) | 9 (70) |
| projectMasters | 82 (51) | 21 (323) | 20 (215) | 21 (321) | 23 (213) | 15 (1354) | 15 (219) |
| recent-history | 212 (11) | – | – | – | – | – | – |
| summary-facets | 140 (26) | 28 (136) | 28 (88) | 27 (130) | 31 (78) | 31 (579) | 35 (81) |
| summary-page | 122 (26) | 33 (136) | 30 (88) | 28 (130) | 35 (78) | 32 (579) | 37 (81) |
| users | 24 (51) | 8 (323) | 8 (215) | 7 (321) | 9 (213) | 4 (1354) | 7 (219) |
| validate | 5 (51) | 6 (323) | 7 (215) | 5 (321) | 5 (213) | 7 (1354) | 5 (219) |