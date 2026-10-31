# Stepped load test — `final-step3`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 3.4 | 2 | 18 | 59 | 0 | 2 | 1 | 15 | 0.0 | 37.2 | 3.9 | 0.3 | 0.1 | 0.0 |
| 5 | 13.3 | 2 | 20 | 133 | 0 | 7 | 5 | 18 | 0.0 | 48.4 | 16.0 | 0.7 | 0.8 | 0.0 |
| 10 | 28.3 | 2 | 16 | 114 | 0 | 12 | 10 | 17 | 0.0 | 59.4 | 31.1 | 1.2 | 1.3 | 0.0 |
| 20 | 55.7 | 2 | 26 | 113 | 0 | 29 | 20 | 18 | 0.0 | 52.0 | 76.7 | 3.5 | 2.9 | 0.1 |
| 35 | 100.2 | 2 | 32 | 133 | 0 | 69 | 46 | 29 | 0.0 | 71.9 | 150.7 | 4.4 | 3.2 | 0.3 |
| 50 | 148.9 | 2 | 33 | 135 | 0 | 111 | 72 | 37 | 0.0 | 92.9 | 226.5 | 4.0 | 3.6 | 0.5 |
| 75 | 216.5 | 2 | 40 | 166 | 0 | 175 | 111 | 47 | 0.0 | 101.1 | 347.8 | 6.8 | 6.5 | 1.1 |
| 100 | 299.5 | 2 | 43 | 185 | 0 | 240 | 165 | 56 | -0.1 | 110.3 | 490.4 | 9.8 | 7.5 | 1.9 |

**Knee:** at 75 VUs (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 1 | 5 | 10 | 20 | 35 | 50 | 75 | 100 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| directions | 2 | 2 | 2 | 2 | 2 | 2 | 3 | 5 |
| divisions | 1 | 2 | 2 | 2 | 2 | 2 | 3 | 5 |
| documents-by-dao | 3 | 2 | 2 | 2 | 3 | 3 | 3 | 4 |
| download | – | – | – | – | 6 | 5 | 6 | 6 |
| kpis | – | – | – | – | 89 | 54 | 56 | 96 |
| my-notifications | 12 | 30 | 13 | 23 | 38 | 36 | 43 | 47 |
| password-status | 2 | 2 | 2 | 2 | 2 | 2 | 2 | 3 |
| pending-action-projects | – | – | – | – | 83 | 79 | 217 | 128 |
| project-full | 5 | 7 | 6 | 7 | 7 | 10 | 15 | 20 |
| projectMasters | 12 | 8 | 7 | 9 | 26 | 24 | 30 | 37 |
| projects | 76 | 179 | 174 | 163 | 206 | 327 | 417 | 480 |
| recent-history | – | – | – | – | 203 | 333 | 393 | 305 |
| summary-facets | 18 | 19 | 24 | 33 | 38 | 39 | 56 | 56 |
| summary-page | 20 | 20 | 24 | 40 | 42 | 43 | 60 | 59 |
| users | 3 | 3 | 3 | 3 | 8 | 8 | 13 | 15 |
| validate | 3 | 2 | 2 | 2 | 3 | 3 | 11 | 12 |