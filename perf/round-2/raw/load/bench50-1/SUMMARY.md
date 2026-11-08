# Stepped load test — `bench50-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.9 | 2 | 25 | 55 | 0 | 56 | 60 | 19 | 0.0 | 60.1 | 140.9 | 2.8 | 1.8 | 0.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 92 |
| directions | 3 |
| divisions | 3 |
| documents-by-dao | 4 |
| download | 6 |
| kpis | 54 |
| my-notifications | 34 |
| password-status | 2 |
| pending-action-projects | 96 |
| project-full | 13 |
| projectMasters | 21 |
| recent-history | 211 |
| summary-facets | 39 |
| summary-page | 40 |
| users | 10 |
| validate | 6 |