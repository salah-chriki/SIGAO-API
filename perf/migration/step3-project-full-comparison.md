# ADR 0002 step 3: `/projects/{id}/full` vs `/projects`

API http://localhost:5011/api. Every project in each user's list, compared in canonical form (sorted keys, array order kept).

| user | projects in list | identical via /full | list bytes | largest /full bytes | list ms | /full median ms | out of scope → 403 | unknown id |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| admin@onssa.gov.ma | 5,003 | 5,003 | 121,292,985 | 134,028 | 6,404 | 17 | 0/0 | 404 |
| perf.sm.0017@sigao.test | 429 | 429 | 9,816,788 | 106,650 | 546 | 16 | 25/25 | 404 |
| perf.sm.0001@sigao.test | 260 | 260 | 6,491,287 | 123,088 | 164 | 16 | 25/25 | 404 |
| perf.st.0064@sigao.test | 260 | 260 | 6,491,287 | 123,088 | 179 | 16 | 25/25 | 404 |
| perf.ce.0008@sigao.test | 260 | 260 | 6,491,287 | 123,088 | 188 | 16 | 25/25 | 404 |
| perf.sb.0022@sigao.test | 689 | 689 | 16,308,072 | 123,088 | 540 | 15 | 25/25 | 404 |
| perf.sor.0020@sigao.test | 260 | 260 | 6,491,287 | 123,088 | 206 | 16 | 25/25 | 404 |
| perf.tp.0020@sigao.test | 689 | 689 | 16,308,072 | 123,088 | 420 | 16 | 25/25 | 404 |

**Result: no differences.**

