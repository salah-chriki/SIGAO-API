# Trace breakdown — `J2-ADMIN.trace.json.gz`

Times in ms from the first data request. TTFB = request sent → first response byte (for Server Actions this is the Next.js server + the .NET API behind it).

| request | sent | TTFB | download | done | bytes |
|---|---:|---:|---:|---:|---:|
| `GET /api/auth/validate` | 0 | 6 | 0 | 6 | 629 |
| `GET /api/auth/password-status` | 8 | 4 | 0 | 12 | 366 |
| `POST /daos` | 14 | 4 | 1 | 18 | 1,385 |
| `GET /api/auth/password-status` | 28 | 5 | 0 | 33 | 366 |
| `POST /daos` | 63 | 6 | 1 | 70 | 2,093 |
| `POST /daos` | 84 | 22 | 9 | 116 | 0 |
| `POST /daos` | 108 | 60 | 31 | 199 | 0 |
| `POST /daos` | 169 | 5 | 0 | 174 | 520 |
| `POST /daos` | 176 | 78 | 0 | 254 | 3,540 |
| `POST /daos` | 256 | 73 | 4 | 332 | 0 |
| `POST /daos` | 2,175 | 95 | 0 | 2,270 | 2,859 |
| `POST /daos` | 2,400 | 73 | 0 | 2,474 | 3,314 |

## Main-thread long tasks (> 50 ms)

| start | duration | top activities (ms) |
|---:|---:|---|
| 332 | 264 | FunctionCall 264, MajorGC 14, MinorGC 14 |
| 1,103 | 88 | EventDispatch 262, FunctionCall 87, MinorGC 3 |
| 1,321 | 87 | EventDispatch 261, FunctionCall 87, MinorGC 5 |
| 1,536 | 87 | EventDispatch 260, FunctionCall 86, MinorGC 5 |
| 1,913 | 262 | FunctionCall 262, MinorGC 11, V8.GC_SCAVENGER 10 |
| 2,218 | 177 | EventDispatch 177, FunctionCall 176, RunMicrotasks 176 |
| 2,475 | 107 | FunctionCall 107, MinorGC 5, V8.GC_SCAVENGER 5 |

Long tasks total: 1,072 ms