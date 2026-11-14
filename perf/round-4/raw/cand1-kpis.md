API http://localhost:5013/api, DB SIGAO_DB_PERF_R3, curl, 5 requests after one warm-up

| endpoint | role | status | bytes | median ms (min–max) |
|---|---|---:|---:|---|
| `projects/kpis` | Admin | 200 | 1161386 | **33** (32–55) |
| `projects/kpis` | SM* | 200 | 98748 | **23** (22–25) |
| `projects/kpis` | ST | 200 | 59788 | **20** (19–25) |
| `projects/kpis` | CE | 200 | 59788 | **20** (19–26) |
| `projects/kpis` | SB | 200 | 158533 | **31** (31–33) |
