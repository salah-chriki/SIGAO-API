# Stepped load test — `step1-on-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 151.5 | 2 | 65 | 215 | 0 | 243 | 108 | 44 | 0.0 | 261.8 | 458.2 | 7.9 | 8.8 | 1.1 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 4 |
| divisions | 3 |
| documents-by-dao | 3 |
| download | 5 |
| kpis | 72 |
| my-notifications | 48 |
| password-status | 3 |
| projectMasters | 33 |
| projects | 439 |
| recent-history | 261 |
| summary-facets | 47 |
| summary-page | 49 |
| users | 11 |
| validate | 13 |