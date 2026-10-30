# Stepped load test — `head-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 129.9 | 4 | 371 | 740 | 0 | 549 | 307 | 82 | 0.0 | 357.5 | 977.7 | 13.9 | 19.1 | 2.3 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 9 |
| divisions | 9 |
| documents-by-dao | 5 |
| download | 8 |
| kpis | 217 |
| my-notifications | 649 |
| password-status | 5 |
| projectMasters | 61 |
| projects | 710 |
| recent-history | 396 |
| summary | 696 |
| users | 24 |
| validate | 28 |