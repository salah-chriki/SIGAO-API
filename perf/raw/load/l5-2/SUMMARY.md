# Stepped load test — `l5-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 147.0 | 2 | 131 | 361 | 0 | 354 | 142 | 62 | 0.0 | 245.2 | 629.6 | 10.0 | 12.4 | 1.9 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 5 |
| divisions | 4 |
| documents-by-dao | 3 |
| download | 6 |
| kpis | 108 |
| my-notifications | 59 |
| password-status | 3 |
| projectMasters | 38 |
| projects | 478 |
| recent-history | 289 |
| summary | 65 |
| users | 14 |
| validate | 19 |