# Trace breakdown — `J2-ADMIN.trace.json.gz`

Times in ms from the first data request. TTFB = request sent → first response byte (for Server Actions this is the Next.js server + the .NET API behind it).

| request | sent | TTFB | download | done | bytes |
|---|---:|---:|---:|---:|---:|
| `GET /api/auth/validate` | 0 | 7 | 0 | 7 | 629 |
| `GET /api/auth/password-status` | 8 | 3 | 0 | 11 | 366 |
| `POST /daos` | 13 | 3 | 0 | 17 | 1,385 |
| `POST /daos` | 17 | 3 | 0 | 21 | 2,093 |
| `POST /daos` | 21 | 16 | 5 | 42 | 0 |
| `POST /daos` | 38 | 2,912 | 1,146 | 4,097 | 0 |
| `POST /daos` | 2,961 | 121 | 30 | 3,112 | 0 |
| `POST /daos` | 3,083 | 5 | 0 | 3,088 | 520 |
| `GET /api/auth/password-status` | 4,126 | 5 | 0 | 4,131 | 366 |
| `POST /daos` | 4,132 | 1,991 | 2,842 | 8,965 | 0 |

## Main-thread long tasks (> 50 ms)

| start | duration | top activities (ms) |
|---:|---:|---|
| 3,624 | 472 | RunMicrotasks 472, MinorGC 22, V8.GC_SCAVENGER 22 |
| 6,163 | 1,627 | RunMicrotasks 1,627, FunctionCall 1,599, MinorGC 65 |
| 7,790 | 1,175 | Layout 704, UpdateLayoutTree 264, Paint 14 |
| 8,965 | 51 | RunMicrotasks 0 |
| 9,839 | 451 | EventDispatch 1,029, UpdateLayoutTree 269, FunctionCall 128 |
| 10,290 | 110 | Paint 27 |
| 10,524 | 402 | EventDispatch 971, UpdateLayoutTree 169, FunctionCall 167 |
| 10,926 | 73 | Paint 17 |
| 11,123 | 208 | EventDispatch 575, FunctionCall 160, Layout 25 |
| 11,501 | 77 | EventDispatch 75, RunMicrotasks 72, UpdateLayoutTree 54 |
| 11,839 | 112 | EventDispatch 107, FunctionCall 106, RunMicrotasks 105 |

Long tasks total: 4,759 ms