# Stepped load test — `head-noise-3`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 129.0 | 4 | 365 | 729 | 0 | 538 | 301 | 82 | 0.0 | 335.2 | 980.9 | 14.6 | 18.9 | 1.9 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 10 |
| divisions | 9 |
| documents-by-dao | 6 |
| download | 10 |
| kpis | 163 |
| my-notifications | 652 |
| password-status | 5 |
| projectMasters | 67 |
| projects | 740 |
| recent-history | 615 |
| summary | 645 |
| users | 30 |
| validate | 27 |