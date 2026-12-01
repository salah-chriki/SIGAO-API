# Stepped load test — `head-noise-1`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 101.7 | 6 | 672 | 2,532 | 0 | 435 | 274 | 82 | 0.0 | 342.0 | 757.0 | 10.4 | 20.0 | 2.2 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 17 |
| divisions | 11 |
| documents-by-dao | 28 |
| download | 14 |
| kpis | 589 |
| my-notifications | 1,373 |
| password-status | 7 |
| projectMasters | 309 |
| projects | 2,532 |
| recent-history | 1,636 |
| summary | 1,009 |
| users | 73 |
| validate | 64 |