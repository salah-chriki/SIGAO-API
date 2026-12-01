# Stepped load test — `stepped-baseline`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 3.5 | 2 | 16 | 33 | 0 | 2 | 1 | 10 | 0.0 | 18.6 | 2.3 | 0.0 | 0.0 | 0.0 |
| 5 | 13.0 | 2 | 16 | 32 | 0 | 4 | 4 | 7 | 0.0 | 25.8 | 9.3 | 0.2 | 0.1 | 0.0 |
| 10 | 28.7 | 2 | 17 | 28 | 0 | 6 | 9 | 7 | 0.0 | 32.3 | 19.9 | 0.2 | 0.1 | 0.0 |
| 20 | 58.7 | 2 | 20 | 37 | 0 | 16 | 18 | 11 | 0.0 | 39.1 | 45.6 | 0.5 | 0.3 | 0.1 |
| 35 | 102.9 | 2 | 24 | 54 | 0 | 37 | 39 | 17 | 0.0 | 60.2 | 103.1 | 2.0 | 1.9 | 0.1 |
| 50 | 149.5 | 2 | 25 | 53 | 0 | 56 | 58 | 19 | 0.0 | 58.3 | 139.0 | 2.9 | 2.3 | 0.2 |
| 75 | 227.0 | 2 | 25 | 56 | 0 | 81 | 84 | 19 | 0.0 | 63.4 | 223.2 | 3.8 | 2.2 | 0.2 |
| 100 | 305.2 | 2 | 27 | 62 | 0 | 114 | 123 | 27 | 0.0 | 66.8 | 342.6 | 4.9 | 2.5 | 0.4 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 1 | 5 | 10 | 20 | 35 | 50 | 75 | 100 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | 33 | 48 | 42 | 59 | 67 | 84 | 85 | 110 |
| directions | 2 | 2 | 2 | 2 | 3 | 3 | 3 | 3 |
| divisions | 2 | 2 | 2 | 2 | 2 | 2 | 2 | 3 |
| documents-by-dao | 10 | 3 | 3 | 3 | 4 | 4 | 5 | 6 |
| download | – | – | – | – | 7 | 5 | 7 | 8 |
| kpis | – | – | – | – | 56 | 45 | 47 | 61 |
| my-notifications | 12 | 11 | 13 | 17 | 30 | 32 | 31 | 32 |
| password-status | 2 | 2 | 2 | 2 | 2 | 2 | 2 | 3 |
| pending-action-projects | – | – | – | – | 93 | 75 | 105 | 118 |
| project-full | 33 | 7 | 6 | 7 | 8 | 9 | 11 | 13 |
| projectMasters | 9 | 7 | 8 | 11 | 20 | 22 | 23 | 24 |
| recent-history | – | – | – | – | 190 | 207 | 195 | 233 |
| summary-facets | 16 | 20 | 24 | 27 | 35 | 32 | 38 | 38 |
| summary-page | 17 | 18 | 25 | 27 | 35 | 34 | 41 | 41 |
| users | 3 | 3 | 3 | 3 | 8 | 8 | 10 | 10 |
| validate | 2 | 3 | 2 | 3 | 3 | 6 | 5 | 7 |