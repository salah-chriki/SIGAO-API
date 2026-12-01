# Stepped load test — `step2-on-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 155.6 | 2 | 59 | 184 | 0 | 208 | 103 | 37 | 0.0 | 179.5 | 423.6 | 7.6 | 7.4 | 0.7 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 3 |
| download | 5 |
| kpis | 75 |
| my-notifications | 41 |
| password-status | 2 |
| pending-action-projects | 86 |
| projectMasters | 27 |
| projects | 345 |
| recent-history | 232 |
| summary-facets | 43 |
| summary-page | 45 |
| users | 9 |
| validate | 11 |