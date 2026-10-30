# Stepped load test — `l2-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 147.3 | 2 | 120 | 325 | 0 | 361 | 138 | 62 | 0.0 | 235.1 | 634.2 | 10.8 | 11.6 | 1.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 2 |
| download | 5 |
| kpis | 75 |
| my-notifications | 49 |
| password-status | 3 |
| projectMasters | 34 |
| projects | 445 |
| recent-history | 423 |
| summary | 58 |
| users | 11 |
| validate | 15 |