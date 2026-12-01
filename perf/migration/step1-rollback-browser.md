# Step 1 rollback rehearsal (one build; flag switched per reload)

| user | state | count in title | table rows rendered | pager |
|---|---|---:|---:|---|
| admin@onssa.gov.ma | 1. flag off (before) | 5003 | 5003 | no |
| admin@onssa.gov.ma | 2. flag on | 5003 | 50 | yes |
| admin@onssa.gov.ma | 3. flag off again (rollback) | 5003 | 5003 | no |
| perf.sm.0017@sigao.test | 1. flag off (before) | 429 | 429 | no |
| perf.sm.0017@sigao.test | 2. flag on | 429 | 50 | yes |
| perf.sm.0017@sigao.test | 3. flag off again (rollback) | 429 | 429 | no |
