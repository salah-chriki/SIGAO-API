# Stepped load test — `bench50-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 157.9 | 2 | 25 | 53 | 0 | 56 | 59 | 16 | 0.0 | 61.5 | 154.7 | 2.8 | 2.9 | 0.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| dashboard-projects | 85 |
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 4 |
| download | 6 |
| kpis | 66 |
| my-notifications | 33 |
| password-status | 2 |
| pending-action-projects | 101 |
| project-full | 11 |
| projectMasters | 22 |
| recent-history | 167 |
| summary-facets | 34 |
| summary-page | 35 |
| users | 8 |
| validate | 6 |