# Journeys: `step3-off` → `step3-on-second` (flag on measured second)

Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when the two runs' ranges don't overlap; ≈ = within noise.

| journey | role | metric | before | after | change | budget |
|---|---|---|---:|---:|---|---|
| J3 | ADMIN | load-dao-detail | 4,558 / 5,110 | 554 / 626 | **−4,004** |  |
| J3 | ADMIN | LCP | 4,292 / 4,848 | 276 / 344 | **−4,016** | ✅ |
| J3 | ADMIN | INP | 0 / 0 | 0 / 0 | ≈ | ✅ |
| J3 | SM | load-dao-detail | 774 / 822 | 532 / 576 | **−242** |  |
| J3 | SM | consult-documents | 2,974 / 3,278 | 3,045 / 3,227 | ≈ |  |
| J3 | SM | transmit-to-ce | 688 / 767 | 367 / 405 | **−321** |  |
| J3 | SM | LCP | 508 / 564 | 248 / 300 | **−260** | ✅ |
| J3 | SM | INP | 24 / 40 | 24 / 32 | ≈ | ✅ |