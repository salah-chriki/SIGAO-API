# Architecture material, round-2 baseline

Commits: SIGAO-3 `856c347`, SIGAO-API `dde6a97`. Same tools as round 1 (`../../../raw/architecture/`).

| File | What | Produced by |
|---|---|---|
| `web-deps.md` (+ `web-deps.json`, not committed) | Frontend module graph, cross-folder edges, cycles, fan-in | dependency-cruiser 16.10.4 + `scripts/web_deps_summary.py` |
| `api-deps.md` | Backend layer edges | `scripts/api_deps_summary.py` |
| `api-layers.txt` | Round-1 layer fitness check | `scripts/check_api_layers.py` |
| `change-coupling-{web,api}.md` | Hotspots and files that change together (all history) | `scripts/change_coupling.py` |

## Compared with round 1

| | Round 1 (2026-10-30) | Round 2 | Note |
|---|---:|---:|---|
| Frontend modules / import edges | 230 / 1,200 | 318 / 1,432 | Documents v2, inbox, skeletons, design work |
| Frontend import cycles | 27 | **11** | All 11 still run through `lib/types.ts` (models ↔ types barrel) or `auth-store` ↔ `project-store`; the React-context link round 1 found is gone |
| dependency-cruiser rules (`npm run check:deps`) | pass (baseline) | **pass** (11 known violations) | |
| API layer check (`check_api_layers.py`) | pass | **FAIL: 7 new violations** | see below |

## API layer check fails at HEAD

`api-layers.txt`. The rule list was last updated 2026-10-31 (`7c9a36b`); two later commits break it:

- **`ProjectRepository.cs` → 6 `Dashboard*Dto` types** (`DashboardProjectDto`, `DashboardDaoDto`, `DashboardMarketDto`,
  `DashboardContractDto`, `DashboardHistoryDto`, `DashboardIdDto`): introduced by ADR 0002 step 4 (`eb3ffaf`,
  `GET /projects/dashboard-projects`), which projects straight into DTOs in the repository.
- **`DossierService.cs` → `AppDbContext`**: Documents v2 (`0b18f63`) reads the context directly instead of a repository.
- One stale entry: `AuditLogService.cs → AppDbContext` no longer exists and should leave the known list.

This check is the proposed pipeline's PR gate (`azure-pipelines.yml`, stage Checks), so it would fail every PR from
this branch. Whether the step-4 projection is a legitimate exception (a read model built in SQL is the point of the
step) or should move is a Phase 2/7 question; no change made in Phase 1.

## Change coupling (unchanged picture)

- Web hotspots are still the per-role DAO views: `sm-dao-view` (59 revisions), `st-dao-view` (42), `ce-dao-view` (37),
  `sb-dao-view` (35), then `auth-store` (36) and `daos/page` (34).
- API hotspots are still the project slice: `ProjectService` (54), `ProjectsController` (36), `ProjectRepository` (31).
