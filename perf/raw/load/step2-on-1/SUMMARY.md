# Stepped load test — `step2-on-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 153.9 | 2 | 62 | 192 | 0 | 212 | 104 | 38 | -0.0 | 179.2 | 420.4 | 7.6 | 7.5 | 0.8 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 2 |
| download | 5 |
| kpis | 83 |
| my-notifications | 41 |
| password-status | 2 |
| pending-action-projects | 134 |
| projectMasters | 28 |
| projects | 346 |
| recent-history | 245 |
| summary-facets | 45 |
| summary-page | 46 |
| users | 12 |
| validate | 10 |