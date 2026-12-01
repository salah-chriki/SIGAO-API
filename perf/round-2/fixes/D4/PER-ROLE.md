# Per-role latency at 50 VUs — D4a-bench50-1, D4a-bench50-2

Seeded runs, each on a fresh database and API (`env/run-load.sh bench`). Plateau only. VU mix per 50: ST 25, SM 6, CE 6, SB 4, SOR 4, TP 4, Admin 1 (`load/k6-stepped.js`).

## All calls per role: p95 ms per run (median ms, requests, failed)

| role | D4a-bench50-1 | D4a-bench50-2 | p95 range |
|---|---|---|---|
| ADMIN | **84** (2, 535, 0) | **98** (2, 525, 0) | 84–98 |
| CE | **20** (2, 3,151, 0) | **22** (2, 3,136, 0) | 20–22 |
| SB | **22** (2, 2,114, 0) | **24** (2, 2,104, 0) | 22–24 |
| SM | **26** (2, 3,203, 0) | **28** (2, 3,169, 0) | 26–28 |
| SOR | **21** (2, 2,093, 0) | **20** (2, 2,101, 0) | 20–21 |
| ST | **22** (2, 12,862, 0) | **22** (2, 12,838, 0) | 22–22 |
| TP | **23** (2, 2,159, 0) | **23** (2, 2,151, 0) | 23–23 |

## p95 ms per role × endpoint, [min–max over the 2 runs] (budget 300; ⚠ ≥ half of it)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 52–57 | 57–59 | 55–63 | 133–135 | 65–71 | 99–104 |
| directions | 2–2 | 3–3 | 3–5 | 3–3 | 2–3 | 3–3 | 2–3 |
| divisions | 2–4 | 2–2 | 2–3 | 2–3 | 2–3 | 2–2 | 2–3 |
| documents-by-dao | 3–3 | 4–4 | 4–7 | 3–11 | 4–5 | 4–5 | 5–8 |
| download | 4–5 | 6–8 | 5–5 | 6–9 | 6–6 | – | 7–7 |
| kpis | 53–54 | – | – | – | – | – | – |
| my-notifications | 4–4 | 18–20 | 20–23 | 51–58 | 17–18 | 24–24 | 18–19 |
| password-status | 2–3 | 2–2 | 2–2 | 2–2 | 2–3 | 2–3 | 2–3 |
| pending-action-projects | 77–77 | – | – | – | – | – | – |
| project-full | 5–16 | 7–14 | 9–18 | 11–17 | 11–22 | 10–12 | 8–10 |
| projectMasters | 35–51 | 9–12 | 9–10 | 13–15 | 12–14 | 10–11 | 11–12 |
| recent-history | 2–4 | – | – | – | – | – | – |
| summary-facets | 123–172 ⚠ | 26–31 | 31–32 | 25–26 | 37–40 | 31–31 | 37–40 |
| summary-page | 120–174 ⚠ | 26–30 | 32–33 | 26–29 | 33–40 | 32–34 | 40–46 |
| users | 22–24 | 8–8 | 8–9 | 7–8 | 8–9 | 4–4 | 5–6 |
| validate | 2–7 | 5–7 | 5–6 | 3–7 | 5–6 | 4–6 | 8–8 |

## Highest per-role endpoint p95 (worst run)

- ADMIN `summary-page`: 174 ms
- ADMIN `summary-facets`: 172 ms
- SOR `dashboard-projects`: 135 ms
- TP `dashboard-projects`: 104 ms
- ADMIN `pending-action-projects`: 77 ms
- ST `dashboard-projects`: 71 ms
- SM `dashboard-projects`: 63 ms
- SB `dashboard-projects`: 59 ms
