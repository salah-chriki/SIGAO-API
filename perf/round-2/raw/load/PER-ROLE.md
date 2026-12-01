# Per-role latency at 50 VUs — bench50-1, bench50-2, bench50-3, bench50-4

Seeded runs, each on a fresh database and API (`env/run-load.sh bench`). Plateau only. VU mix per 50: ST 25, SM 6, CE 6, SB 4, SOR 4, TP 4, Admin 1 (`load/k6-stepped.js`).

## All calls per role: p95 ms per run (median ms, requests, failed)

| role | bench50-1 | bench50-2 | bench50-3 | bench50-4 | p95 range |
|---|---|---|---|---|---|
| ADMIN | **119** (2, 515, 0) | **114** (2, 515, 0) | **103** (2, 525, 0) | **113** (2, 515, 0) | 103–119 |
| CE | **23** (2, 3,136, 0) | **23** (2, 3,136, 0) | **23** (2, 3,126, 0) | **25** (2, 3,134, 0) | 23–25 |
| SB | **23** (2, 2,089, 0) | **23** (2, 2,116, 0) | **22** (2, 2,094, 0) | **24** (2, 2,084, 0) | 22–24 |
| SM | **30** (2, 3,158, 0) | **30** (2, 3,172, 0) | **29** (2, 3,175, 0) | **31** (2, 3,183, 0) | 29–31 |
| SOR | **24** (2, 2,083, 0) | **23** (2, 2,077, 0) | **23** (2, 2,081, 0) | **24** (2, 2,083, 0) | 23–24 |
| ST | **24** (2, 12,768, 0) | **23** (2, 12,872, 0) | **23** (2, 12,790, 0) | **24** (2, 12,814, 0) | 23–24 |
| TP | **24** (2, 2,149, 0) | **24** (2, 2,167, 0) | **22** (2, 2,144, 0) | **24** (2, 2,151, 0) | 22–24 |

## p95 ms per role × endpoint, [min–max over the 4 runs] (budget 300; ⚠ ≥ half of it)

| endpoint | ADMIN | CE | SB | SM | SOR | ST | TP |
|---|---:|---:|---:|---:|---:|---:|---:|
| dashboard-projects | – | 55–61 | 59–71 | 56–63 | 129–149 | 72–78 | 105–112 |
| directions | 2–3 | 2–3 | 2–3 | 3–3 | 2–5 | 3–3 | 2–3 |
| divisions | 2–3 | 2–3 | 2–4 | 2–3 | 2–4 | 2–2 | 2–5 |
| documents-by-dao | 4–19 | 3–6 | 4–14 | 3–7 | 3–14 | 3–5 | 3–10 |
| download | 3–5 | 5–8 | 6–11 | 6–7 | 5–6 | – | 5–6 |
| kpis | 43–83 | – | – | – | – | – | – |
| my-notifications | 9–10 | 21–25 | 22–25 | 50–57 | 20–25 | 26–28 | 16–24 |
| password-status | 2–2 | 2–3 | 2–2 | 2–4 | 2–3 | 2–2 | 2–3 |
| pending-action-projects | 70–101 | – | – | – | – | – | – |
| project-full | 6–15 | 7–16 | 7–16 | 8–22 | 7–15 | 9–13 | 7–14 |
| projectMasters | 82–114 | 20–24 | 19–26 | 21–23 | 23–26 | 13–15 | 15–18 |
| recent-history | 167–229 ⚠ | – | – | – | – | – | – |
| summary-facets | 140–163 ⚠ | 27–31 | 26–29 | 26–35 | 27–44 | 30–33 | 35–39 |
| summary-page | 122–166 ⚠ | 32–33 | 28–31 | 28–34 | 30–40 | 32–34 | 36–42 |
| users | 23–27 | 7–8 | 8–9 | 7–8 | 8–10 | 4–6 | 5–7 |
| validate | 5–12 | 6–10 | 3–7 | 5–9 | 5–11 | 5–7 | 5–10 |

## Highest per-role endpoint p95 (worst run)

- ADMIN `recent-history`: 229 ms
- ADMIN `summary-page`: 166 ms
- ADMIN `summary-facets`: 163 ms
- SOR `dashboard-projects`: 149 ms
- ADMIN `projectMasters`: 114 ms
- TP `dashboard-projects`: 112 ms
- ADMIN `pending-action-projects`: 101 ms
- ADMIN `kpis`: 83 ms
