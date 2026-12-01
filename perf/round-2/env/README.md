# Round 2 environment

Everything below runs on the one Windows machine (SQL Server Express `.\SQLEXPRESS01`, 12 threads).

## Database

`SIGAO_DB_PERF_R2`, built 2026-11-08 06:51 by the generator, which now migrates to the code's schema:

```bash
TARGET_DB=SIGAO_DB_PERF_R2 perf/datagen/run.sh     # 5000 projects, 400 users, seed 1, anchor 2026-10-30
```

- 5,003 projects, 416 users (400 generated + 16 from the dev DB), 114,113 history rows, schema at
  `20261104220530_DossierV2Consultations`. Log: `run-sh.txt`; invariants: `validate-perf-r2.txt`; history actions
  after `NormaliseHistoryActions`: `history-actions.txt`.
- Generated users' passwords were set 2026-11-08; they expire around **2026-12-08**. Re-run the line above after that.
- Round 1's `SIGAO_DB_PERF` is left untouched as its reference.

**Why not a copy of round 1's database** (tried first, then replaced the same day): `SIGAO_DB_PERF` had been written to
by the app after it was generated. Compared with a fresh `run.sh` (same seed), it held one extra project with its
draft entry and 9 documents, and five extra history entries on generated DAOs, all timestamped 2026-11-04, plus 18
dev-DB users since deleted from `SIGAO_DB_MULTI_LOT`. Every generator-written row (400 users, markets, history and
documents of generated projects) was identical. The fresh build is clean and is what CI reproduces.

## Pointing the tooling at it

No file changes needed; every script takes the database as a parameter:

| Tool | How |
|---|---|
| Release API | `dotnet run -c Release --no-launch-profile -- "--ConnectionStrings:DefaultConnection=Server=.\SQLEXPRESS01;Database=SIGAO_DB_PERF_R2;Trusted_Connection=True;TrustServerCertificate=True"` (plus `ASPNETCORE_ENVIRONMENT=Production`, as round 1's bench entry) |
| `scripts/journeys.mjs`, `scripts/api_snapshot.py` | `PERF_DB=SIGAO_DB_PERF_R2` |
| `load/export_users.py` | third argument: `python load/export_users.py load/users.json '.\SQLEXPRESS01' SIGAO_DB_PERF_R2` |

Before any load or journey run: stop the owner's Debug API (it shares the CPU) and record the commits of both repos.

## Fixed while building it: the generator didn't migrate

`datagen/run.sh` cloned `SIGAO_DB_MULTI_LOT` (at migration `20260708142706`) and never applied migrations, so the
proposed Perf stage in `azure-pipelines.yml` would have started the API at HEAD on a schema without
`Documents.FileVersion` and `DocumentConsultations` (needed since `0b18f63`). `run.sh` now applies EF's idempotent
migration script after generating (see `datagen/README.md` step 4).
