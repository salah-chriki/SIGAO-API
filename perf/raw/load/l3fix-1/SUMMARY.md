# Stepped load test — `l3fix-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 133.8 | 3 | 296 | 632 | 0 | 558 | 252 | 88 | 0.0 | 333.6 | 996.0 | 14.3 | 19.5 | 2.5 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 8 |
| divisions | 8 |
| documents-by-dao | 5 |
| download | 6 |
| kpis | 219 |
| my-notifications | 548 |
| password-status | 4 |
| projectMasters | 55 |
| projects | 614 |
| recent-history | 440 |
| summary | 566 |
| users | 23 |
| validate | 29 |