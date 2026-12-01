# Journeys: `step2-off` → `step2-on`

Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when the two runs' ranges don't overlap; ≈ = within noise.

| journey | role | metric | before | after | change | budget |
|---|---|---|---:|---:|---|---|
| J1 | ADMIN | load-login | 315 / 358 | 312 / 491 | ≈ |  |
| J1 | ADMIN | submit-to-dashboard | 4,467 / 4,786 | 1,136 / 1,608 | **−3,331** |  |
| J1 | ADMIN | LCP | 396 / 404 | 400 / 544 | ≈ | ✅ |
| J1 | ADMIN | INP | 16 / 16 | 16 / 24 | ≈ | ✅ |
| J1 | SM | load-login | 307 / 355 | 338 / 382 | ≈ |  |
| J1 | SM | submit-to-dashboard | 686 / 741 | 942 / 1,014 | +256 (worse) |  |
| J1 | SM | LCP | 392 / 404 | 428 / 448 | +36 (worse) | ✅ |
| J1 | SM | INP | 16 / 24 | 16 / 24 | ≈ | ✅ |
| J1 | ST | load-login | 308 / 360 | 326 / 384 | ≈ |  |
| J1 | ST | submit-to-dashboard | 582 / 604 | 742 / 746 | +160 (worse) |  |
| J1 | ST | LCP | 392 / 396 | 428 / 436 | +36 (worse) | ✅ |
| J1 | ST | INP | 16 / 24 | 16 / 16 | ≈ | ✅ |
| J2 | ADMIN | load-daos | 6,090 / 6,374 | 442 / 483 | **−5,648** |  |
| J2 | ADMIN | type-search | 1,446 / 1,567 | 665 / 676 | **−781** |  |
| J2 | ADMIN | filter-stage | 470 / 506 | 448 / 524 | ≈ |  |
| J2 | ADMIN | LCP | 6,100 / 6,380 | 412 / 476 | **−5,688** | ✅ |
| J2 | ADMIN | INP | 472 / 552 | 120 / 120 | **−352** | ✅ |
| J2 | SM | load-daos | 681 / 737 | 296 / 350 | **−385** |  |
| J2 | SM | type-search | 437 / 453 | 660 / 711 | +223 (worse) |  |
| J2 | SM | filter-stage | 296 / 316 | 335 / 355 | ≈ |  |
| J2 | SM | LCP | 696 / 748 | 312 / 368 | **−384** | ✅ |
| J2 | SM | INP | 24 / 32 | 32 / 48 | ≈ | ✅ |
| J2 | ST | load-daos | 438 / 549 | 259 / 292 | **−179** |  |
| J2 | ST | type-search | 428 / 439 | 628 / 645 | +200 (worse) |  |
| J2 | ST | filter-stage | 300 / 331 | 355 / 374 | +55 (worse) |  |
| J2 | ST | LCP | 504 / 564 | 268 / 304 | **−236** | ✅ |
| J2 | ST | INP | 32 / 56 | 40 / 56 | ≈ | ✅ |