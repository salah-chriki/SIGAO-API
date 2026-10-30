# Stepped load test — `l3-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 133.8 | 3 | 275 | 586 | 0 | 554 | 237 | 79 | -0.0 | 340.6 | 1016.0 | 15.0 | 20.0 | 2.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 8 |
| divisions | 8 |
| documents-by-dao | 4 |
| download | 7 |
| kpis | 181 |
| my-notifications | 509 |
| password-status | 4 |
| projectMasters | 56 |
| projects | 588 |
| recent-history | 554 |
| summary | 509 |
| users | 19 |
| validate | 28 |