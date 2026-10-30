# Stepped load test — `head-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 129.3 | 4 | 389 | 761 | 0 | 532 | 319 | 85 | 0.0 | 335.1 | 958.2 | 14.4 | 18.9 | 2.3 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 9 |
| divisions | 9 |
| documents-by-dao | 6 |
| download | 8 |
| kpis | 224 |
| my-notifications | 693 |
| password-status | 5 |
| projectMasters | 70 |
| projects | 727 |
| recent-history | 613 |
| summary | 698 |
| users | 30 |
| validate | 31 |