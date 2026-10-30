# Stepped load test — `l1-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 146.0 | 2 | 170 | 418 | 0 | 442 | 167 | 69 | 0.0 | 296.2 | 770.8 | 11.6 | 14.5 | 1.5 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 4 |
| divisions | 4 |
| documents-by-dao | 4 |
| download | 5 |
| kpis | 162 |
| my-notifications | 60 |
| password-status | 3 |
| projectMasters | 39 |
| projects | 492 |
| recent-history | 326 |
| summary | 465 |
| users | 15 |
| validate | 20 |