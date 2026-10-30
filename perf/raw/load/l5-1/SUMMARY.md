# Stepped load test — `l5-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 148.6 | 2 | 130 | 358 | 0 | 349 | 148 | 65 | 0.0 | 261.9 | 630.7 | 10.1 | 12.6 | 1.7 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 4 |
| divisions | 4 |
| documents-by-dao | 3 |
| download | 6 |
| kpis | 73 |
| my-notifications | 60 |
| password-status | 3 |
| projectMasters | 39 |
| projects | 491 |
| recent-history | 390 |
| summary | 59 |
| users | 15 |
| validate | 17 |