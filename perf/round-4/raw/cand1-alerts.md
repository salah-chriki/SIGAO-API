API http://localhost:5013/api, DB SIGAO_DB_PERF_R3, curl, 5 requests after one warm-up

| endpoint | role | status | bytes | median ms (min–max) |
|---|---|---:|---:|---|
| `alerts` | Admin | 200 | 4292685 | **716** (681–793) |
| `alerts?projectId=H1` | Admin | 200 | 896 | **17** (17–22) |
| `alerts` | SM* | 200 | 244898 | **117** (111–128) |
| `alerts?projectId=H1` | SM* | 200 | 1653 | **18** (17–19) |
| `alerts` | ST | 200 | 78354 | **71** (69–91) |
| `alerts?projectId=P` | ST | 200 | 70 | **5** (5–22) |
| `alerts` | CE | 200 | 24724 | **84** (75–106) |
| `alerts?projectId=P` | CE | 200 | 70 | **6** (6–6) |
| `alerts` | SB | 200 | 70008 | **274** (265–310) |
| `alerts?projectId=P` | SB | 200 | 70 | **7** (6–7) |
