# Lighthouse LCP budgets

2026-10-31T05:55:46.473Z · http://localhost:3100 · flags {"PER_VIEW_DATA":false} · desktop, no throttling · median of 3 runs

| page | path | user | LCP ms, median (runs) | TBT ms | budget ms | |
|---|---|---|---:|---:|---:|---|
| login | `/login` | – | **445** (451, 445, 434) | 0 | 2500 | ok |
| daos-admin | `/daos` | admin@onssa.gov.ma | **7318** (6719, 7318, 8514) | 2449 | 2500 | **OVER** |
| daos-sm | `/daos` | perf.sm.0017@sigao.test | **929** (1014, 920, 929) | 109 | 2500 | ok |
| dashboard-admin | `/dashboard` | admin@onssa.gov.ma | **4408** (4344, 4408, 4491) | 56 | 2500 | **OVER** |
| dashboard-sm | `/dashboard` | perf.sm.0017@sigao.test | **1296** (1065, 1296, 1421) | 104 | 2500 | ok |

TBT is reported, not budgeted: INP needs real interactions and is measured by perf/scripts/journeys.mjs.
