# Stepped load test — `smoke`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | total CPU % | thread-pool queue | GC heap MB | alloc MB/s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 5 | 23.0 | 2 | 107 | 131 | 0 | – | – | – | – | – | – |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 5 |
|---|---:|
| directions | 2 |
| divisions | 2 |
| documents-by-dao | 3 |
| my-notifications | 131 |
| password-status | 50 |
| projectMasters | 6 |
| projects | 111 |
| summary | 107 |
| users | 3 |
| validate | 3 |