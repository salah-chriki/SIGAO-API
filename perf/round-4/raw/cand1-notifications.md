API http://localhost:5013/api, DB SIGAO_DB_PERF_R3, curl, 5 requests after one warm-up

| endpoint | role | status | bytes | median ms (min–max) |
|---|---|---:|---:|---|
| `notifications/my-notifications` | Admin | 200 | 2 | **2** (2–2) |
| `notifications/my-notifications?limit=30` | Admin | 200 | 2 | **2** (2–2) |
| `notifications/my-notifications` | SM* | 200 | 14956075 | **257** (247–274) |
| `notifications/my-notifications?limit=30` | SM* | 200 | 14956075 | **242** (226–259) |
| `notifications/my-notifications` | ST | 200 | 334148 | **60** (44–84) |
| `notifications/my-notifications?limit=30` | ST | 200 | 334148 | **54** (51–78) |
| `notifications/my-notifications` | CE | 200 | 36131 | **58** (47–130) |
| `notifications/my-notifications?limit=30` | CE | 200 | 36131 | **65** (47–83) |
| `notifications/my-notifications` | SB | 200 | 106370 | **20** (17–24) |
| `notifications/my-notifications?limit=30` | SB | 200 | 106370 | **18** (17–19) |
