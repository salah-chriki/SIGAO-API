# Stepped load test — `step3-on-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 156.1 | 2 | 31 | 132 | 0 | 121 | 76 | 33 | 0.0 | 110.0 | 263.8 | 5.2 | 4.4 | 0.4 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 3 |
| download | 5 |
| kpis | 49 |
| my-notifications | 34 |
| password-status | 2 |
| pending-action-projects | 80 |
| project-full | 11 |
| projectMasters | 24 |
| projects | 353 |
| recent-history | 270 |
| summary-facets | 40 |
| summary-page | 41 |
| users | 8 |
| validate | 6 |