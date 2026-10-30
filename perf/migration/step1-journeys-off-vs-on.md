# Journeys: `step1-off` → `step1-on`

Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when the two runs' ranges don't overlap; ≈ = within noise.

| journey | role | metric | before | after | change | budget |
|---|---|---|---:|---:|---|---|
| J1 | ADMIN | load-login | 329 / 365 | 311 / 326 | ≈ |  |
| J1 | ADMIN | submit-to-dashboard | 4,955 / 5,048 | 4,931 / 5,121 | ≈ |  |
| J1 | ADMIN | LCP | 404 / 440 | 404 / 416 | ≈ | ✅ |
| J1 | ADMIN | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J1 | SM | load-login | 322 / 379 | 322 / 369 | ≈ |  |
| J1 | SM | submit-to-dashboard | 742 / 1,634 | 738 / 755 | ≈ |  |
| J1 | SM | LCP | 404 / 436 | 400 / 412 | ≈ | ✅ |
| J1 | SM | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J1 | ST | load-login | 359 / 365 | 317 / 322 | ≈ |  |
| J1 | ST | submit-to-dashboard | 634 / 687 | 610 / 689 | ≈ |  |
| J1 | ST | LCP | 400 / 412 | 412 / 420 | ≈ | ✅ |
| J1 | ST | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J2 | ADMIN | load-daos | 6,894 / 7,421 | 450 / 471 | **−6,444** |  |
| J2 | ADMIN | type-search | 1,810 / 1,962 | 684 / 704 | **−1,126** |  |
| J2 | ADMIN | filter-stage | 545 / 598 | 495 / 592 | ≈ |  |
| J2 | ADMIN | LCP | 6,832 / 7,416 | 440 / 464 | **−6,392** | ✅ |
| J2 | ADMIN | INP | 672 / 728 | 120 / 136 | **−552** | ✅ |
| J2 | SM | load-daos | 802 / 823 | 290 / 303 | **−512** |  |
| J2 | SM | type-search | 450 / 462 | 648 / 697 | +198 (worse) |  |
| J2 | SM | filter-stage | 322 / 339 | 327 / 380 | ≈ |  |
| J2 | SM | LCP | 820 / 844 | 304 / 316 | **−516** | ✅ |
| J2 | SM | INP | 32 / 48 | 32 / 56 | ≈ | ✅ |
| J2 | ST | load-daos | 492 / 624 | 242 / 276 | **−250** |  |
| J2 | ST | type-search | 428 / 454 | 631 / 642 | +203 (worse) |  |
| J2 | ST | filter-stage | 339 / 354 | 325 / 375 | ≈ |  |
| J2 | ST | LCP | 576 / 644 | 244 / 280 | **−332** | ✅ |
| J2 | ST | INP | 40 / 64 | 40 / 48 | ≈ | ✅ |
| J3 | SM | load-dao-detail | 833 / 894 | 884 / 919 | ≈ |  |
| J3 | SM | consult-documents | 2,991 / 3,265 | 2,998 / 3,052 | ≈ |  |
| J3 | SM | transmit-to-ce | 742 / 780 | 665 / 746 | ≈ |  |
| J3 | SM | LCP | 568 / 632 | 584 / 632 | ≈ | ✅ |
| J3 | SM | INP | 32 / 40 | 24 / 40 | ≈ | ✅ |
| J4 | ST | load-dao-detail | 711 / 785 | 735 / 763 | ≈ |  |
| J4 | ST | upload-document | 156 / 203 | 145 / 182 | ≈ |  |
| J4 | ST | LCP | 416 / 472 | 408 / 444 | ≈ | ✅ |
| J4 | ST | INP | 48 / 56 | 32 / 56 | ≈ | ✅ |