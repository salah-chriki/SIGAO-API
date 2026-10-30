# Stepped load test — `head-noise-2`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 50 | 103.1 | 5 | 538 | 2,031 | 0 | 436 | 265 | 74 | -0.0 | 397.0 | 781.3 | 11.4 | 16.5 | 1.8 |

**Knee:** not reached (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 50 |
|---|---:|
| directions | 13 |
| divisions | 12 |
| documents-by-dao | 26 |
| download | 9 |
| kpis | 890 |
| my-notifications | 1,176 |
| password-status | 5 |
| projectMasters | 244 |
| projects | 1,580 |
| recent-history | 1,745 |
| summary | 821 |
| users | 61 |
| validate | 40 |