# Stepped load test — `step3-s2mix-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 154.8 | 2 | 57 | 174 | 0 | 220 | 95 | 32 | 0.0 | 223.0 | 445.1 | 8.0 | 7.3 | 0.5 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 2 |
| divisions | 2 |
| documents-by-dao | 2 |
| download | 4 |
| kpis | 52 |
| my-notifications | 36 |
| password-status | 2 |
| pending-action-projects | 89 |
| projectMasters | 24 |
| projects | 335 |
| recent-history | 195 |
| summary-facets | 39 |
| summary-page | 41 |
| users | 8 |
| validate | 10 |