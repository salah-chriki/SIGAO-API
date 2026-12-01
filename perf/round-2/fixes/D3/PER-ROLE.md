# Per-role latency at 50 VUs — D3-bench50-1, D3-bench50-2

Seeded runs, each on a fresh database and API (`env/run-load.sh bench`). Plateau only. VU mix per 50: ST 25, SM 6, CE 6, SB 4, SOR 4, TP 4, Admin 1 (`load/k6-stepped.js`).

## All calls per role: p95 ms per run (median ms, requests, failed)

| role | D3-bench50-1 | D3-bench50-2 | p95 range |
|---|---|---|---|
| ADMIN | **90** (2, 525, 0) | **87** (2, 525, 0) | 87–90 |
| CE | **22** (2, 3,134, 0) | **20** (2, 3,138, 0) | 20–22 |
| SB | **21** (2, 2,084, 0) | **21** (2, 2,104, 0) | 21–21 |
| SM | **27** (2, 3,175, 0) | **27** (2, 3,202, 0) | 27–27 |
| SOR | **22** (2, 2,093, 0) | **22** (2, 2,101, 0) | 22–22 |
| ST | **21** (2, 12,828, 0) | **21** (2, 12,858, 0) | 21–21 |
| TP | **21** (2, 2,157, 0) | **23** (2, 2,159, 0) | 21–23 |

## p95 ms per role × endpoint, [min–max over the 2 runs] (budget 300; ⚠ ≥ half of it)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 49–50 | 63–68 | 50–54 | 125–133 | 63–69 | 103–103 |
| directions | 3–3 | 2–3 | 3–3 | 2–3 | 2–3 | 3–3 | 2–3 |
| divisions | 2–2 | 2–2 | 2–2 | 2–2 | 2–2 | 2–2 | 2–2 |
| documents-by-dao | 2–2 | 3–4 | 4–6 | 4–5 | 3–4 | 3–4 | 8–8 |
| download | 4–11 | 5–6 | 5–6 | 5–5 | 5–5 | – | 4–6 |
| kpis | 47–54 | – | – | – | – | – | – |
| my-notifications | 8–9 | 20–21 | 20–22 | 49–50 | 22–23 | 23–24 | 16–18 |
| password-status | 2–3 | 2–2 | 2–2 | 2–2 | 2–2 | 2–2 | 2–2 |
| pending-action-projects | 57–82 | – | – | – | – | – | – |
| project-full | 14–16 | 7–9 | 8–20 | 12–15 | 8–9 | 10–10 | 8–8 |
| projectMasters | 81–83 | 18–19 | 19–19 | 19–20 | 22–23 | 12–13 | 14–16 |
| recent-history | 2–9 | – | – | – | – | – | – |
| summary-facets | 127–145 | 28–28 | 24–27 | 25–25 | 31–39 | 28–29 | 30–32 |
| summary-page | 125–125 | 29–30 | 28–30 | 26–27 | 32–41 | 29–30 | 34–35 |
| users | 19–25 | 8–8 | 7–8 | 6–7 | 7–8 | 4–4 | 4–4 |
| validate | 5–6 | 5–6 | 4–6 | 3–4 | 3–6 | 5–6 | 2–4 |

## Highest per-role endpoint p95 (worst run)

- ADMIN `summary-facets`: 145 ms
- SOR `dashboard-projects`: 133 ms
- ADMIN `summary-page`: 125 ms
- TP `dashboard-projects`: 103 ms
- ADMIN `projectMasters`: 83 ms
- ADMIN `pending-action-projects`: 82 ms
- ST `dashboard-projects`: 69 ms
- SB `dashboard-projects`: 68 ms
