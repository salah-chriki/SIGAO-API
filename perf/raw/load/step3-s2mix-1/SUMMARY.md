# Stepped load test — `step3-s2mix-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 155.7 | 2 | 55 | 180 | 0 | 214 | 98 | 36 | 0.0 | 199.9 | 430.7 | 8.0 | 7.1 | 0.5 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 2 |
| divisions | 2 |
| documents-by-dao | 2 |
| download | 4 |
| kpis | 49 |
| my-notifications | 37 |
| password-status | 2 |
| pending-action-projects | 75 |
| projectMasters | 25 |
| projects | 362 |
| recent-history | 216 |
| summary-facets | 39 |
| summary-page | 40 |
| users | 9 |
| validate | 10 |