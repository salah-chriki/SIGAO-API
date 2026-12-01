# Stepped load test — `l1-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 146.2 | 2 | 163 | 402 | 0 | 431 | 164 | 69 | 0.0 | 280.7 | 761.8 | 12.1 | 14.1 | 1.4 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 4 |
| divisions | 4 |
| documents-by-dao | 3 |
| download | 5 |
| kpis | 119 |
| my-notifications | 59 |
| password-status | 3 |
| projectMasters | 37 |
| projects | 475 |
| recent-history | 321 |
| summary | 406 |
| users | 13 |
| validate | 22 |