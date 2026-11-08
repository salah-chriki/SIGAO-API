# Stepped load test — `stepped-extended`

Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.

| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % | thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 150 | 315.0 | 2 | 27 | 64 | 0 | 115 | 129 | 28 | 0.0 | 74.7 | 316.6 | 5.3 | 3.1 | 0.5 |
| 200 | 442.1 | 3 | 32 | 72 | 0 | 171 | 183 | 37 | 0.0 | 80.8 | 441.6 | 5.4 | 3.3 | 0.9 |
| 300 | 595.6 | 4 | 41 | 94 | 0 | 243 | 272 | 54 | 0.0 | 85.1 | 659.7 | 7.1 | 4.2 | 1.6 |
| 400 | 835.2 | 11 | 146 | 280 | 0 | 364 | 472 | 84 | 0.0 | 106.5 | 848.6 | 9.5 | 9.0 | 6.5 |
| 600 | 712.7 | 358 | 1,209 | 2,042 | 20 | 376 | 470 | 87 | 0.0 | 197.8 | 719.2 | 9.1 | 14.5 | 114.3 |

**Knee:** at 600 VUs (rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).

## p95 ms per endpoint per step

| endpoint | 150 | 200 | 300 | 400 | 600 |
|---|---:|---:|---:|---:|---:|
| dashboard-projects | 109 | 118 | 144 | 330 | 1,765 |
| directions | 5 | 7 | 10 | 25 | 665 |
| divisions | 4 | 6 | 9 | 25 | 638 |
| documents-by-dao | 7 | 11 | 14 | 37 | 978 |
| download | 7 | 11 | 15 | 48 | 1,144 |
| kpis | 47 | 74 | 104 | 283 | 968 |
| my-notifications | 33 | 42 | 59 | 205 | 1,391 |
| password-status | 3 | 5 | 8 | 18 | 448 |
| pending-action-projects | 128 | 241 | 191 | 502 | 1,966 |
| project-full | 15 | 20 | 30 | 89 | 2,507 |
| projectMasters | 24 | 31 | 45 | 172 | 979 |
| recent-history | 236 | 377 | 305 | 1,568 | 30,170 |
| summary-facets | 37 | 51 | 65 | 232 | 1,224 |
| summary-page | 37 | 48 | 64 | 236 | 1,420 |
| users | 11 | 14 | 19 | 118 | 991 |
| validate | 8 | 11 | 14 | 38 | 498 |