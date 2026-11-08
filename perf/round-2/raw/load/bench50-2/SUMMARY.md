# Stepped load test — `bench50-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.9 | 2 | 25 | 53 | 0 | 56 | 59 | 16 | 0.0 | 61.5 | 154.7 | 2.8 | 2.9 | 0.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 85 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 4 |
| download | 6 |
| kpis | 66 |
| my-notifications | 33 |
| password-status | 2 |
| pending-action-projects | 101 |
| project-full | 11 |
| projectMasters | 22 |
| recent-history | 167 |
| summary-facets | 34 |
| summary-page | 35 |
| users | 8 |
| validate | 6 |

## Per role: median / p95 / p99 ms (requests, failed) per step

| role | 50 |
|---|---|
| ADMIN | 2 / 114 / 159 (515, 0) |
| CE | 2 / 23 / 41 (3,136, 0) |
| SB | 2 / 23 / 48 (2,116, 0) |
| SM | 2 / 30 / 55 (3,172, 0) |
| SOR | 2 / 23 / 39 (2,077, 0) |
| ST | 2 / 23 / 41 (12,872, 0) |
| TP | 2 / 24 / 81 (2,167, 0) |

## Per role × endpoint: p95 ms at 50 VUs (n)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 61 (105) | 67 (68) | 63 (90) | 139 (65) | 73 (377) | 106 (68) |
| directions | 3 (50) | 2 (324) | 2 (217) | 3 (321) | 2 (212) | 3 (1362) | 3 (221) |
| divisions | 2 (50) | 2 (324) | 2 (217) | 2 (321) | 2 (212) | 2 (1362) | 2 (221) |
| documents-by-dao | 4 (13) | 5 (81) | 6 (59) | 7 (101) | 5 (68) | 3 (402) | 5 (71) |
| download | 3 (15) | 5 (106) | 7 (82) | 6 (142) | 5 (87) | – | 5 (93) |
| kpis | 66 (11) | – | – | – | – | – | – |
| my-notifications | 9 (50) | 22 (324) | 24 (217) | 57 (321) | 21 (212) | 26 (1363) | 24 (221) |
| password-status | 2 (89) | 2 (543) | 2 (366) | 2 (552) | 3 (359) | 2 (2348) | 2 (374) |
| pending-action-projects | 101 (11) | – | – | – | – | – | – |
| project-full | 14 (13) | 16 (81) | 15 (59) | 8 (101) | 11 (68) | 11 (402) | 7 (71) |
| projectMasters | 84 (50) | 20 (324) | 26 (217) | 23 (321) | 23 (212) | 14 (1363) | 18 (221) |
| recent-history | 167 (11) | – | – | – | – | – | – |
| summary-facets | 148 (26) | 27 (138) | 26 (90) | 26 (130) | 27 (79) | 30 (584) | 38 (82) |
| summary-page | 166 (26) | 33 (138) | 28 (90) | 28 (130) | 30 (79) | 33 (584) | 36 (82) |
| users | 26 (50) | 7 (324) | 8 (217) | 7 (321) | 8 (212) | 4 (1363) | 5 (221) |
| validate | 9 (50) | 7 (324) | 3 (217) | 9 (321) | 11 (212) | 5 (1362) | 7 (221) |