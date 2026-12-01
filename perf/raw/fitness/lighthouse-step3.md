# Lighthouse LCP budgets

2026-10-31T07:37:19.709Z · http://localhost:3100 · flags from the build · desktop, no throttling · median of 3 runs

| page | path | user | LCP ms, median (runs) | TBT ms | budget ms | |
|---|---|---|---:|---:|---:|---|
| login | `/login` | – | **443** (419, 454, 443) | 0 | 2500 | ok |
| daos-admin | `/daos` | admin@onssa.gov.ma | **567** (567, 535, 776) | 177 | 2500 | ok |
| daos-sm | `/daos` | perf.sm.0017@sigao.test | **480** (527, 461, 480) | 0 | 2500 | ok |
| dashboard-admin | `/dashboard` | admin@onssa.gov.ma | **624** (652, 606, 624) | 8 | 2500 | ok |
| dashboard-sm | `/dashboard` | perf.sm.0017@sigao.test | **556** (506, 556, 563) | 326 | 2500 | ok |
| detail-sm | `/dao/002b5190-934a-b4ca-2ea5-62324e1672d2` | perf.sm.0017@sigao.test | **414** (447, 414, 362) | 0 | 2500 | ok |
| detail-admin | `/dao/002b5190-934a-b4ca-2ea5-62324e1672d2` | admin@onssa.gov.ma | **596** (531, 596, 669) | 0 | 2500 | ok |

TBT is reported, not budgeted: INP needs real interactions and is measured by perf/scripts/journeys.mjs.
