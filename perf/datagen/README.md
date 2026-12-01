# Perf data generator

Builds `SIGAO_DB_PERF`, a production-scale copy of the dev database, for load tests and query plans.

```bash
perf/datagen/run.sh                 # 5000 projects, 400 users, seed 1
perf/datagen/run.sh 15000 1000 1    # scale up: projects, users, seed
```

What it does:

1. **Clones** `SIGAO_DB_MULTI_LOT` with `clone-db.sql`. It uses a COPY_ONLY backup and drops and recreates the target, so the dev DB is never written to.
2. **Writes sample files** at 200 KB, 1 MB and 4 MB into `uploads/documents/perf/`, which is gitignored. Every generated document points at one of them, so downloads return real bytes.
3. **Generates data** with `generate.sql`, a set-based script that takes about 10 s at the default scale. Every id and random draw is a hash of the seed and the row key, so the same arguments always produce identical rows (verified by comparing checksums across two runs). The script refuses to run against a database whose name lacks `PERF`.
4. **Migrates** the result to the code's schema with EF's idempotent migration script, so a source DB that lags the
   code (as `SIGAO_DB_MULTI_LOT` does) still gives a database the API at HEAD can run on. It runs after generating,
   like a production deploy: data migrations such as `NormaliseHistoryActions` rewrite the generated rows. `dotnet-ef`
   is installed at the manifest's version into `obj/perf-tools` (or set `DOTNET_EF`).
5. **Validates** with `validate.sql`. It checks referential and workflow invariants and fails the run if any is broken, then prints the distributions.

Launch the API against it with the `sigao-api-perf` entry in `sigao/.claude/launch.json`.

## Data shape (mirrors the dev data and the code)

- **Projects and DAOs:** one DAO per project. The DAO stage runs from ELABORATION to CONTRACTING; later stages live on `Markets`.
- **Markets:** each lot of a CONTRACTING DAO is awarded to its lowest bid and gets one market and contract. Contract flags are consistent with the market stage.
- **Documents:** every document has `DocumentableType = 'Dao'` and is keyed by `ProjectId`. That includes the Marché and OS documents.
- **Revisions:** keyed by `DaoId`.
- **History:** `ProjectHistories.Action` strings are the ones the frontend writes. Each notification goes to the next actor in the workflow.
- **Generated users:**
  - E-mail: `perf.<role>.<nnnn>@sigao.test`.
  - Password: same as the dev Admin; the hash is copied, never written in clear.
  - `PasswordLastChangedAt` is set to the time of the run, so the 30-day expiry doesn't block a test. Re-run the generator if the database is older than about 25 days.
  - Each user gets one `UserProjectAccess` row.

## Volume assumptions (placeholders until real numbers arrive)

| Knob | Default | Assumption |
|---|---|---|
| Projects | 5,000 | About 3 years of activity, with growth weighted towards recent months |
| Users | 400 | ST 50 %, SM 10 %, CE 10 %, SOR 10 %, SB 8 %, TP 8 %, Consultant 4 % |
| Lots per DAO | 1 (55 %), 2–3 (30 %), 4–8 (15 %) | Multi-lot is common |
| Bids per lot | 2–8 | Only from AWARDING onwards |
| Time to contracting | about 200 days | Older projects are further along |
| Division skew | quadratic | A few divisions are hot; the top direction holds about 16 % of projects |

Default output: about 114k history rows, 104k notifications, 35k bids, 33k documents, 11k lots and 6.7k markets, for 0.85 GB in total. The busiest SM has about 2.3k notifications.

Not generated: `AuditLogs` and `UserPermissions`, which are empty in dev as well.
