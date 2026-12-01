# Stepped load test — `final-per-view`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 3.5 | 2 | 44 | 50 | 0 | 2 | 1 | 18 | 0.0 | 94.6 | 4.6 | 0.1 | 0.0 | 0.0 |
| 5 | 13.9 | 2 | 43 | 86 | 0 | 10 | 6 | 20 | 0.0 | 91.9 | 21.8 | 0.4 | 0.3 | 0.0 |
| 10 | 28.4 | 2 | 43 | 114 | 0 | 22 | 12 | 23 | 0.0 | 94.0 | 3.7 | 1.0 | 0.8 | 0.1 |
| 20 | 57.9 | 2 | 47 | 116 | 0 | 45 | 25 | 22 | 0.0 | 88.9 | 0.0 | 2.7 | 1.7 | 0.1 |
| 35 | 98.9 | 2 | 64 | 179 | 0 | 160 | 67 | 38 | 0.0 | 228.0 | 497.7 | 5.8 | 6.4 | 0.5 |
| 50 | 147.6 | 2 | 73 | 250 | 0 | 205 | 108 | 49 | 0.0 | 195.9 | 380.3 | 7.1 | 8.1 | 0.6 |
| 75 | 217.5 | 3 | 76 | 287 | 0 | 311 | 165 | 65 | 0.0 | 239.2 | 556.4 | 9.8 | 10.3 | 1.6 |
| 100 | 280.4 | 4 | 141 | 566 | 0 | 450 | 252 | 81 | 0.0 | 360.0 | 815.0 | 11.2 | 14.7 | 4.0 |

**Knee:** at 100 VUs (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 1 | 5 | 10 | 20 | 35 | 50 | 75 | 100 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| directions | 2 | 2 | 2 | 2 | 2 | 3 | 7 | 11 |
| divisions | 2 | 2 | 2 | 2 | 2 | 3 | 5 | 10 |
| documents-by-dao | 11 | 2 | 2 | 2 | 2 | 3 | 4 | 6 |
| download | – | – | – | – | 4 | 5 | 5 | 9 |
| kpis | – | – | – | – | 56 | 93 | 77 | 104 |
| my-notifications | 8 | 11 | 11 | 18 | 41 | 45 | 57 | 120 |
| password-status | 2 | 2 | 2 | 2 | 2 | 2 | 4 | 5 |
| pending-action-projects | – | – | – | – | 83 | 557 | 113 | 246 |
| projectMasters | 6 | 7 | 8 | 8 | 28 | 35 | 37 | 95 |
| projects | 60 | 97 | 136 | 145 | 268 | 396 | 520 | 822 |
| recent-history | – | – | – | – | 262 | 423 | 324 | 576 |
| summary-facets | 18 | 19 | 26 | 28 | 44 | 66 | 58 | 133 |
| summary-page | 18 | 19 | 27 | 29 | 49 | 74 | 62 | 146 |
| users | 3 | 3 | 3 | 3 | 10 | 12 | 15 | 32 |
| validate | 2 | 2 | 2 | 2 | 11 | 13 | 16 | 28 |