# Journeys: `step2-off-second` → `step2-on-first`

Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when the two runs' ranges don't overlap; ≈ = within noise.

| journey | role | metric | before | after | change | budget |
|---|---|---|---:|---:|---|---|
| J1 | SM | load-login | 323 / 330 | 309 / 324 | ≈ |  |
| J1 | SM | submit-to-dashboard | 725 / 843 | 744 / 817 | ≈ |  |
| J1 | SM | LCP | 408 / 420 | 404 / 408 | ≈ | ✅ |
| J1 | SM | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J1 | ST | load-login | 307 / 312 | 316 / 318 | ≈ |  |
| J1 | ST | submit-to-dashboard | 598 / 610 | 607 / 634 | ≈ |  |
| J1 | ST | LCP | 392 / 416 | 392 / 408 | ≈ | ✅ |
| J1 | ST | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |