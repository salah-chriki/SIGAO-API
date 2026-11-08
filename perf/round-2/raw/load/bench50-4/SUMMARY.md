# Stepped load test — `bench50-4`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.4 | 2 | 26 | 54 | 0 | 55 | 59 | 18 | 0.0 | 66.3 | 143.2 | 2.8 | 2.1 | 0.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 91 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 5 |
| download | 7 |
| kpis | 83 |
| my-notifications | 35 |
| password-status | 2 |
| pending-action-projects | 70 |
| project-full | 12 |
| projectMasters | 23 |
| recent-history | 229 |
| summary-facets | 36 |
| summary-page | 39 |
| users | 9 |
| validate | 7 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 113 / 166 (515, 0) |
| CE | 2 / 25 / 46 (3,134, 0) |
| SB | 2 / 24 / 48 (2,084, 0) |
| SM | 2 / 31 / 51 (3,183, 0) |
| SOR | 2 / 24 / 65 (2,083, 0) |
| ST | 2 / 24 / 40 (12,814, 0) |
| TP | 2 / 24 / 77 (2,151, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 59 (106) | 62 (69) | 57 (90) | 149 (67) | 72 (378) | 112 (66) |
| directions | 2 (50) | 3 (324) | 3 (214) | 3 (322) | 5 (213) | 3 (1357) | 2 (219) |
| divisions | 2 (50) | 2 (324) | 3 (214) | 2 (322) | 4 (213) | 2 (1357) | 3 (219) |
| documents-by-dao | 19 (13) | 3 (82) | 14 (58) | 6 (102) | 3 (68) | 5 (400) | 3 (71) |
| download | 5 (15) | 8 (106) | 8 (82) | 6 (143) | 6 (87) | – | 6 (93) |
| kpis | 83 (11) | – | – | – | – | – | – |
| my-notifications | 10 (50) | 25 (324) | 25 (214) | 53 (322) | 23 (213) | 26 (1357) | 16 (219) |
| password-status | 2 (89) | 3 (542) | 2 (359) | 3 (554) | 2 (359) | 2 (2336) | 2 (372) |
| pending-action-projects | 70 (11) | – | – | – | – | – | – |
| project-full | 15 (13) | 13 (82) | 14 (58) | 22 (102) | 12 (68) | 10 (400) | 7 (71) |
| projectMasters | 114 (50) | 24 (324) | 22 (214) | 22 (322) | 26 (213) | 14 (1357) | 15 (219) |
| recent-history | 229 (11) | – | – | – | – | – | – |
| summary-facets | 149 (26) | 31 (136) | 27 (87) | 31 (130) | 33 (78) | 31 (579) | 39 (82) |
| summary-page | 128 (26) | 32 (136) | 31 (87) | 33 (130) | 37 (78) | 33 (579) | 42 (82) |
| users | 23 (50) | 8 (324) | 9 (214) | 7 (322) | 10 (213) | 5 (1357) | 6 (219) |
| validate | 5 (50) | 9 (324) | 7 (214) | 7 (322) | 8 (213) | 7 (1357) | 10 (219) |