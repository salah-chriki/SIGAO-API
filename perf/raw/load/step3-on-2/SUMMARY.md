# Stepped load test — `step3-on-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.5 | 2 | 28 | 114 | 0 | 107 | 68 | 23 | 0.0 | 91.4 | 244.9 | 4.6 | 3.2 | 0.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 2 |
| divisions | 2 |
| documents-by-dao | 3 |
| download | 4 |
| kpis | 72 |
| my-notifications | 29 |
| password-status | 2 |
| pending-action-projects | 134 |
| project-full | 9 |
| projectMasters | 21 |
| projects | 302 |
| recent-history | 316 |
| summary-facets | 35 |
| summary-page | 36 |
| users | 8 |
| validate | 4 |