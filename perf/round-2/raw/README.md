# Round 2 — Phase 1: raw material (baseline, 2026-11-08)

**Code:** SIGAO-3 `856c347`, SIGAO-API `0b18f63` + perf-tooling commits (API code unchanged since `0b18f63`).
**Data:** `SIGAO_DB_PERF_R2` rebuilt by `datagen/run.sh` before every set (5,003 projects, 416 users, migrated to HEAD).
**Machine:** as round 1: one 12-thread Windows box running SQL Server Express (≤ 4 cores, ~1.4 GB buffer pool), the
Release API, `next build && next start`, and the load generator. **Differences from round 1:** the API now runs on
.NET **9.0.0** (round 1: rolled forward to .NET 10), and k6 is **v2.3**. Compare with round 1 only for large effects.

**How to reproduce:** `env/README.md`, then `env/run-journeys.sh <label> <v2> [reps] [journeys]` and
`env/run-load.sh <stepped|bench|flame> <label>`. Both rebuild the database and start the API themselves.

## What is where

| Material | Files | Produced by |
|---|---|---|
| Journeys J1–J5, 5 measured runs each, per step / LCP / INP, waterfalls with sequential (→) and parallel (∥) marked | `journeys/<set>/SUMMARY.md`; cross-set table `journeys/TABLE.md` | `scripts/journeys.mjs`, `summarize_journeys.py`, `journey_table.py` |
| Browser performance traces (run 1 of each journey × role) | `journeys/<set>/*.trace.json.gz` (DevTools → Performance) | `journeys.mjs` |
| Per-request SQL: commands, time, sequential vs parallel | `journeys/T-v2off/API-TRACE.md`, `journeys/T-v2on/API-TRACE.md` | `TRACE=1 env/run-journeys.sh`, `summarize_api_trace.py` |
| Response sizes and server time per role, direct to the API | `api-payloads.md` | `scripts/api_payloads.sh` |
| Bundle composition, preview-library placement, bundle budgets | `bundle/SUMMARY.md` | `next build`, `check:bundle` |
| Load curve 1 → 100 and 100 → 600 VUs with resources; knee | `load/stepped-baseline/`, `load/stepped-extended/` (`SUMMARY.md`, `sqlwaits.tsv`, `dotnet.csv`, `sql-memory-grants.txt`) | `env/run-load.sh stepped` |
| 50-VU noise band (3 runs, seeded, with the k6 budget thresholds) | `load/bench50-{1,2,3}/SUMMARY.md` | `env/run-load.sh bench` |
| CPU profile at 50 VUs | `load/flame-50vu/HOTSPOTS.md` — **not usable this round** (explained there) | `env/run-load.sh flame` |
| Table sizes; index reads/writes and missing-index hints after load | `data/table-sizes.txt`, `data/index-usage-after-flame-run.txt` | DMVs |
| Module graph, layer check, change coupling | `architecture/SUMMARY.md` | dependency-cruiser, `check_api_layers.py`, `change_coupling.py` |

**Journey sets** (each on a fresh database):

| Set | Documents v2 (API + browser) | Journeys | Purpose |
|---|---|---|---|
| `A-v2off` | off (production default) | J1–J4 × 5 | baseline |
| `B-v2on` | on | J1–J5 × 5 | v2 baseline; J4 is n/a with v2 on (its v1 upload buttons don't exist, 5/5 fail by design; J5's `upload-docx` replaces it) |
| `A2-v2off` | off | J1–J4 × 5 | session drift check against A |
| `A3-j3sm-v2off` | off | J3 SM × 5 | `transmit-to-ce` re-measured after fixing a harness artifact (below) |
| `T-v2off`, `T-v2on` | off / on | × 2, API tracing on | SQL per request (slower API: not timings) |

## Baseline against the Phase 0 budgets

Median / p95 [run range] in ms, sets A / A2 / B. Full table: `journeys/TABLE.md`.

| Budget | Worst case measured | Status |
|---|---|---|
| LCP ≤ 2.5 s | Admin `/daos` 380 / 432 · 396 / 400 · 352 / 440 | ✅ |
| **INP ≤ 200 ms** | **Admin `/daos` 168 / 208 · 184 / 208 · 176 / 216** (p95 over in all three sets; median under). All other journeys ≤ 64 | ❌ **p95** |
| J1 login → dashboard ≤ 2.5 s | Admin 997 / 1,057 · 990 / 1,028 · 963 / 1,042 | ✅ |
| API p95 ≤ 300 ms at 50 VUs, all calls | 25 · 25 · 24 ms (3 bench runs, 157–158 req/s; k6 thresholds pass) | ✅ |
| API p95 ≤ 300 ms at 50 VUs, per endpoint | slowest: `recent-history` 211 · 167 · 212; then `pending-action-projects` 95–101, `dashboard-projects` 85–93 | ✅ |
| Download TTFB within the API budget | `download` p95 5–7 ms at 50 VUs | ✅ |
| **J5:** 1 MB PDF, click → first page painted ≤ 1.0 s | 235 / 255 ms (n = 9 previews); 4 MB: 328 / 353; 200 KB: 124 / 246; DOCX (6 KB): 77 / 80 | ✅ |
| **J5:** preview libraries out of every first load | `pdfjs-dist` and `docx-preview` only in lazy chunks | ✅ |
| Round-1 bundle budgets (fitness function) | `/dashboard` +7.9 kB, `/profile` +2.7 kB, `/dao/[id]` +2.6 kB over | ❌ |

**v2 off vs on:** no measurable difference on J1–J3 (all ranges overlap). **Drift A vs A2:** within ranges everywhere.

## Per role at 50 VUs (`load/PER-ROLE.md`, 4 seeded bench runs incl. a re-run `bench50-4`)

| Role (VUs of 50) | p95 all calls | Highest endpoint p95 [run range] |
|---|---|---|
| Admin (1) | 103–119 | `recent-history` 167–229; `/daos` summary 122–166, facets 140–163 |
| SM (6) | 29–31 | `my-notifications` 50–57 (the busiest SM's ~2.3k notifications); `dashboard-projects` 56–63 |
| SOR (4) | 23–24 | `dashboard-projects` 129–149 |
| TP (4) | 22–24 | `dashboard-projects` 105–112 |
| ST (25), CE (6), SB (4) | 22–25 | `dashboard-projects` 55–78 |

Every role and endpoint is within the 300 ms budget; no failed request in 4 runs. Admin's p95 is one VU's ~515 calls,
hence the wider range.

## Load curve and knee

| VUs | 50 | 100 | 200 | 300 | 400 | 600 |
|---|---:|---:|---:|---:|---:|---:|
| req/s | 150 | 305 | 442 | 596 | 835 | 713 |
| p95 ms (all calls) | 25 | 27 | 32 | 41 | **146** | **1,209** |
| SQL CPU (cores) | 0.6 | 1.2 | 1.8 | 2.7 | 4.7 | 4.7 |
| machine CPU | 19 % | 27 % | 37 % | 54 % | 84 % | 87 % |

- **Knee between 300 and 400 VUs** (p95 × 3.5); throughput **falls** past 400, and 600 VUs gives 20 errors.
  Round 1's knee was 35–50 VUs.
- **What saturates:** SQL Server query memory, then CPU. `RESOURCE_SEMAPHORE` (waiting for a memory grant) is 13,047 s
  of the 100 → 600 run's waits, ~10× `SOS_SCHEDULER_YIELD`. Grants are badly oversized (`sql-memory-grants.txt`):
  - `recent-history`'s query: granted **641 MB, used 56 MB**, average 12.7 s under load;
  - `projectMasters` and `/daos` summary queries: granted 90–490 MB, used 0–8 MB.
- At 400 VUs SQL uses ~4.7 cores (Express's scheduler cap is 4) and the machine is at 84 %.

## Data access patterns

- **Read-heavy:** after a 50-VU run, reads per write are 157 (Users) to > 10,000 (`UserProjectAccess`); reference
  tables (`Directions`, `Divisions`) take no writes. Real production ratio still unknown (round 1's open question).
- **Hot keys:** `Users` (52k reads), `UserProjectAccess` (42k), `Directions` (22k), `Divisions` (24k) per run: auth and
  scope data read on almost every request.
- **Largest tables:** history 114k rows / 170 MB, notifications 104k / 143 MB; both grow linearly with workflow activity.
- **Missing-index hints:** `Notifications(UserId)` 60 %, `Projects(DivisionId)` 15–21 %, `ProjectHistories(Timestamp)`
  99 % (one `recent-history` plan), `Daos(Reference)` 83 % (the reference check; production's `UX_Daos_Reference`
  covers it, the perf data skipped it because of duplicate references — the Phase 0 realism gap, now seen in a plan).
- **Staleness tolerances:** Phase 0 (round 1 addendum + Documents v2 never stale).

## Measurement fixes made during Phase 1 (tooling only, no app code)

| Problem | Effect | Fix |
|---|---|---|
| `run.sh` didn't migrate | DB without the v2 schema | migrations after generating (committed `dde6a97`) |
| Auth rate limit (10/min per IP, `f1e57bd`) | J1 rep failed with 429; k6 setup (≤ 600 logins) and the CI Perf stage would fail | lifted in `env/start-api.sh` and the pipeline's API start |
| J3 selectors predate the reworked DAO page; references must be unique | J3 SM failed | new "Consulter" panel; one reference per run |
| `click()` on Confirm retried with back-off while the reference check ran | +~450 ms of harness time in `transmit-to-ce` (A/A2/B: ~950 ms) | wait per animation frame (A3: **545 / 560**) |
| k6 v2 ignores `randomSeed` | unseeded page mix (round 1 saw 365–672 ms spread unseeded) | seeded `Math.random` per VU (verified identical across runs); stepped runs were still unseeded |
| `dotnet-trace` 10 Speedscope output | summarizer counted nothing; leaked the run's throwaway JWT key in a frame name | evented format handled, root pseudo-frames dropped; profile itself still unusable (`load/flame-50vu/HOTSPOTS.md`) |
| `/daos` page size | k6 asked 50 rows, the page asks 20 | k6 aligned to 20 |

## Observations to carry into Phase 2 (evidence only, not yet classified)

1. **Admin `/daos` INP over budget at p95** (168–216 ms; round 1 ended at 120 / 120). The slow interaction is a
   `pointerdown`; each Admin run has ~1.0 s of long tasks and a 72–106 MB heap, against 0 ms and 15 MB for the SM on
   the same page. The data the page fetches is small (≈ 0.2 MB per run).
2. **`recent-history`** is the slowest endpoint at every load (140 ms unloaded, ~210 ms p95 at 50 VUs) and the source
   of the largest memory grant. It costs the same 140 ms for SM / ST / CE while returning `[]` (round 1's "0 items for
   non-admins": takes the newest 25 entries system-wide, then filters to scope).
3. **Oversized memory grants** on the summary and projectMasters queries (granted 90–490 MB, used ≤ 8 MB): these set the
   knee. The knee itself is now at 300–400 VUs, far above the 50-VU budget point.
4. **`transmit-to-ce`** is 545 ms, 400 ms of it the debounce before the reference check (new since round 1's 337 ms).
5. **Bundle growth** on `/dashboard`, `/profile`, `/dao/[id]` (2.6–7.9 kB over the +5 % budgets), cause not yet known.
6. **API layer rule** broken by ADR 0002 step 4 (`ProjectRepository` → 6 dashboard DTOs) and Documents v2
   (`DossierService` → `AppDbContext`).
7. **Large endpoints still reachable:** Admin `GET /projects` 121 MB / 1.5 s and Admin `dashboard-projects` 31 MB /
   0.38 s (no measured Admin page calls either; `/reports` reads `projects`).
8. Login (BCrypt) is ~190 ms of every J1, by design.

## Questions for you (where measurement can't answer)

- Production read/write ratio and request volume per role (round 1's question, still open).
- Should the CPU profile be recovered? It needs either the .NET 10 ASP.NET Core runtime (as round 1 had) or another
  `dotnet-trace` version installed on this machine.
