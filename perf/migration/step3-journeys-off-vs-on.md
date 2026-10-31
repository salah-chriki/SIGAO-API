# Journeys: `step3-off` → `step3-on`

Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when the two runs' ranges don't overlap; ≈ = within noise.

| journey | role | metric | before | after | change | budget |
|---|---|---|---:|---:|---|---|
| J3 | ADMIN | load-dao-detail | 4,558 / 5,110 | 550 / 673 | **−4,008** |  |
| J3 | ADMIN | LCP | 4,292 / 4,848 | 272 / 396 | **−4,020** | ✅ |
| J3 | ADMIN | INP | 0 / 0 | 0 / 0 | ≈ | ✅ |
| J3 | SM | load-dao-detail | 774 / 822 | 537 / 590 | **−237** |  |
| J3 | SM | consult-documents | 2,974 / 3,278 | 2,969 / 3,153 | ≈ |  |
| J3 | SM | transmit-to-ce | 688 / 767 | 337 / 379 | **−351** |  |
| J3 | SM | LCP | 508 / 564 | 256 / 312 | **−252** | ✅ |
| J3 | SM | INP | 24 / 40 | 24 / 32 | ≈ | ✅ |