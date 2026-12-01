# Journeys: `baseline` → `after-phase3`

Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when the two runs' ranges don't overlap; ≈ = within noise.

| journey | role | metric | before | after | change | budget |
|---|---|---|---:|---:|---|---|
| J1 | ADMIN | load-login | 339 / 379 | 310 / 342 | ≈ |  |
| J1 | ADMIN | submit-to-dashboard | 5,534 / 5,683 | 4,835 / 5,345 | ≈ |  |
| J1 | ADMIN | LCP | 404 / 412 | 404 / 432 | ≈ | ✅ |
| J1 | ADMIN | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J1 | SM | load-login | 307 / 334 | 315 / 368 | ≈ |  |
| J1 | SM | submit-to-dashboard | 918 / 1,006 | 757 / 779 | **−161** |  |
| J1 | SM | LCP | 396 / 424 | 400 / 412 | ≈ | ✅ |
| J1 | SM | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J1 | ST | load-login | 327 / 358 | 311 / 328 | ≈ |  |
| J1 | ST | submit-to-dashboard | 741 / 810 | 626 / 644 | **−115** |  |
| J1 | ST | LCP | 408 / 424 | 396 / 408 | ≈ | ✅ |
| J1 | ST | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J2 | ADMIN | load-daos | 8,731 / 9,041 | 6,834 / 8,684 | ≈ |  |
| J2 | ADMIN | type-search | 1,701 / 1,808 | 1,555 / 1,948 | ≈ |  |
| J2 | ADMIN | filter-stage | 485 / 511 | 496 / 597 | ≈ |  |
| J2 | ADMIN | LCP | 8,736 / 9,048 | 6,828 / 8,676 | ≈ | ❌ > 2,500 |
| J2 | ADMIN | INP | 560 / 624 | 552 / 744 | ≈ | ❌ > 200 |
| J2 | SM | load-daos | 1,160 / 1,333 | 745 / 839 | **−415** |  |
| J2 | SM | type-search | 535 / 549 | 445 / 451 | **−90** |  |
| J2 | SM | filter-stage | 317 / 321 | 306 / 331 | ≈ |  |
| J2 | SM | LCP | 1,180 / 1,356 | 752 / 844 | **−428** | ✅ |
| J2 | SM | INP | 56 / 72 | 32 / 40 | **−24** | ✅ |
| J2 | ST | load-daos | 756 / 841 | 484 / 555 | **−272** |  |
| J2 | ST | type-search | 464 / 505 | 413 / 441 | **−51** |  |
| J2 | ST | filter-stage | 314 / 326 | 332 / 345 | ≈ |  |
| J2 | ST | LCP | 780 / 856 | 564 / 568 | **−216** | ✅ |
| J2 | ST | INP | 40 / 64 | 40 / 56 | ≈ | ✅ |
| J3 | SM | load-dao-detail | 986 / 1,052 | 775 / 843 | **−211** |  |
| J3 | SM | consult-documents | 2,955 / 3,041 | 2,946 / 3,120 | ≈ |  |
| J3 | SM | transmit-to-ce | 719 / 772 | 676 / 704 | ≈ |  |
| J3 | SM | LCP | 716 / 796 | 516 / 584 | **−200** | ✅ |
| J3 | SM | INP | 24 / 32 | 24 / 32 | ≈ | ✅ |
| J4 | ST | load-dao-detail | 795 / 874 | 693 / 700 | **−102** |  |
| J4 | ST | upload-document | 146 / 195 | 147 / 169 | ≈ |  |
| J4 | ST | LCP | 488 / 572 | 388 / 404 | **−100** | ✅ |
| J4 | ST | INP | 48 / 56 | 32 / 56 | ≈ | ✅ |