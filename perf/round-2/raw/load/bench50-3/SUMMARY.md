# Stepped load test — `bench50-3`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.2 | 2 | 24 | 51 | 0 | 56 | 59 | 15 | 0.0 | 62.4 | 149.4 | 2.8 | 2.3 | 0.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 93 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 4 |
| download | 6 |
| kpis | 43 |
| my-notifications | 32 |
| password-status | 2 |
| pending-action-projects | 95 |
| project-full | 9 |
| projectMasters | 21 |
| recent-history | 212 |
| summary-facets | 34 |
| summary-page | 37 |
| users | 8 |
| validate | 6 |