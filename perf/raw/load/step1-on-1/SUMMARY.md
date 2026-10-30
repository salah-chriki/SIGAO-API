# Stepped load test — `step1-on-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 152.8 | 2 | 68 | 208 | 0 | 246 | 110 | 44 | 0.0 | 236.0 | 465.0 | 8.0 | 8.8 | 1.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 3 |
| divisions | 2 |
| documents-by-dao | 2 |
| download | 5 |
| kpis | 68 |
| my-notifications | 46 |
| password-status | 2 |
| projectMasters | 32 |
| projects | 409 |
| recent-history | 253 |
| summary-facets | 47 |
| summary-page | 49 |
| users | 10 |
| validate | 12 |