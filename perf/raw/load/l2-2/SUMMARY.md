# Stepped load test — `l2-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 147.4 | 2 | 120 | 328 | 0 | 349 | 147 | 60 | 0.0 | 252.5 | 635.2 | 10.4 | 11.2 | 1.3 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 4 |
| divisions | 3 |
| documents-by-dao | 3 |
| download | 5 |
| kpis | 105 |
| my-notifications | 50 |
| password-status | 3 |
| projectMasters | 38 |
| projects | 471 |
| recent-history | 273 |
| summary | 59 |
| users | 13 |
| validate | 16 |