# Stepped load test — `l3-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 133.7 | 3 | 289 | 619 | 0 | 565 | 247 | 79 | 0.0 | 351.5 | 1030.2 | 14.6 | 20.0 | 2.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 9 |
| divisions | 8 |
| documents-by-dao | 5 |
| download | 7 |
| kpis | 121 |
| my-notifications | 548 |
| password-status | 5 |
| projectMasters | 55 |
| projects | 580 |
| recent-history | 373 |
| summary | 588 |
| users | 21 |
| validate | 31 |