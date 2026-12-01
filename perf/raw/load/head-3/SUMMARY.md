# Stepped load test — `head-3`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 130.1 | 4 | 354 | 701 | 0 | 541 | 303 | 83 | 0.0 | 361.4 | 977.2 | 14.0 | 19.3 | 2.0 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 9 |
| divisions | 9 |
| documents-by-dao | 5 |
| download | 7 |
| kpis | 106 |
| my-notifications | 616 |
| password-status | 5 |
| projectMasters | 62 |
| projects | 668 |
| recent-history | 439 |
| summary | 677 |
| users | 28 |
| validate | 29 |