# Stepped load test — `bench50-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.9 | 2 | 25 | 55 | 0 | 56 | 60 | 19 | 0.0 | 60.1 | 140.9 | 2.8 | 1.8 | 0.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 92 |
| directions | 3 |
| divisions | 3 |
| documents-by-dao | 4 |
| download | 6 |
| kpis | 54 |
| my-notifications | 34 |
| password-status | 2 |
| pending-action-projects | 96 |
| project-full | 13 |
| projectMasters | 21 |
| recent-history | 211 |
| summary-facets | 39 |
| summary-page | 40 |
| users | 10 |
| validate | 6 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 119 / 189 (515, 0) |
| CE | 2 / 23 / 42 (3,136, 0) |
| SB | 2 / 23 / 51 (2,089, 0) |
| SM | 2 / 30 / 53 (3,158, 0) |
| SOR | 2 / 24 / 59 (2,083, 0) |
| ST | 2 / 24 / 44 (12,768, 0) |
| TP | 2 / 24 / 80 (2,149, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 61 (105) | 71 (69) | 61 (91) | 129 (67) | 78 (376) | 105 (67) |
| directions | 3 (50) | 3 (324) | 3 (214) | 3 (320) | 3 (213) | 3 (1352) | 3 (219) |
| divisions | 3 (50) | 3 (324) | 4 (214) | 3 (320) | 2 (213) | 2 (1352) | 5 (219) |
| documents-by-dao | 14 (13) | 3 (82) | 4 (58) | 3 (101) | 7 (68) | 4 (400) | 7 (71) |
| download | 5 (15) | 6 (106) | 11 (82) | 6 (140) | 6 (87) | – | 6 (93) |
| kpis | 54 (11) | – | – | – | – | – | – |
| my-notifications | 9 (50) | 23 (324) | 23 (215) | 53 (320) | 25 (213) | 28 (1352) | 21 (219) |
| password-status | 2 (89) | 2 (543) | 2 (360) | 4 (549) | 2 (359) | 2 (2328) | 3 (371) |
| pending-action-projects | 96 (11) | – | – | – | – | – | – |
| project-full | 6 (13) | 8 (82) | 16 (58) | 10 (101) | 15 (68) | 13 (400) | 14 (71) |
| projectMasters | 84 (50) | 20 (324) | 19 (215) | 22 (320) | 25 (213) | 13 (1352) | 17 (219) |
| recent-history | 211 (11) | – | – | – | – | – | – |
| summary-facets | 163 (26) | 30 (137) | 29 (88) | 35 (128) | 44 (78) | 33 (576) | 36 (81) |
| summary-page | 142 (26) | 32 (137) | 30 (88) | 34 (128) | 40 (78) | 34 (576) | 40 (81) |
| users | 27 (50) | 8 (324) | 8 (214) | 8 (320) | 10 (213) | 6 (1352) | 6 (219) |
| validate | 12 (50) | 10 (324) | 6 (214) | 5 (320) | 7 (213) | 6 (1352) | 7 (219) |