# Trace breakdown — `J2-SM.trace.json.gz`

Times in ms from the first data request. TTFB = request sent → first response byte (for Server Actions this is the Next.js server + the .NET API behind it).

| request | sent | TTFB | download | done | bytes |
|---|---:|---:|---:|---:|---:|
| `GET /api/auth/validate` | 0 | 5 | 0 | 5 | 802 |
| `GET /api/auth/password-status` | 7 | 4 | 0 | 12 | 369 |
| `POST /daos` | 13 | 4 | 0 | 17 | 700 |
| `GET /api/auth/password-status` | 27 | 4 | 0 | 32 | 369 |
| `POST /daos` | 57 | 5 | 1 | 63 | 686 |
| `POST /daos` | 66 | 6 | 0 | 72 | 2,256 |
| `POST /daos` | 82 | 11 | 2 | 95 | 17,339 |
| `POST /daos` | 94 | 72 | 6 | 172 | 64,477 |
| `POST /daos` | 169 | 24 | 0 | 193 | 2,905 |
| `POST /daos` | 194 | 22 | 0 | 216 | 5,494 |
| `POST /daos` | 1,656 | 25 | 0 | 1,681 | 3,016 |
| `POST /daos` | 2,765 | 26 | 0 | 2,791 | 1,247 |

## Main-thread long tasks (> 50 ms)

| start | duration | top activities (ms) |
|---:|---:|---|

Long tasks total: 0 ms