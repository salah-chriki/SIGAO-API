# API contracts for ADR 0002 (Phase 5)

Written before ADR 0002 is implemented. **Not to be edited during the migration.**

## 1. Existing endpoints must not change

`reference-index.json` holds the content hash (canonical JSON: sorted keys, array order kept, login stamps blanked) and the status of 152 responses:
- 11 list endpoints × 8 users in every role: `projects`, `projects/summary`, `projects/kpis`, `projects/recent-history` (default and `limit=20`), `notifications/my-notifications`, `projectMasters`, `users`, `directions`, `divisions`, `auth/validate`;
- 4 per-project endpoints × 2 projects per user.

The reference was taken on the pre-Phase-3 code and has matched every commit since (`../fixes/LOG.md`).

**The no-parameter `GET /projects/summary` is part of this set.** When paging is added, a call without query parameters must still return the full, unpaged list, unchanged.

Check (fresh `SIGAO_DB_PERF` from `datagen/run.sh`, freshly started API):

```bash
PERF_PASSWORD=... python perf/scripts/api_snapshot.py take <dir>
python perf/scripts/api_snapshot.py check <dir> perf/contract/reference-index.json
```

If the generator changes, the reference must be re-taken from code known to be unchanged, as was done in Phase 3.

## 2. New paged summary (ADR 0002, step 1)

`GET /projects/summary?search=&directionId=&stage=&projectMaster=&page=&pageSize=` must return `{ items, total }` such that, **for the same user and data:**

- **`items` == `page`-th slice of size `pageSize` of F, where F is the unpaged summary filtered with the `/daos` rules** pinned in `SIGAO-3/src/app/daos/__tests__/daos-page.characterization.test.tsx`:
  - **Search.** `search` is trimmed and lower-cased; an empty result after trimming matches everything. Otherwise an item matches when `name`, `dao.reference` or `initiator.name` contains it. The project master title is **not** searched.
  - **`directionId` / `stage`.** Equality, or `all` to skip the filter.
  - **`projectMaster`.** Equality, `none` = no project master, or `all`.
  - **Combination.** All filters AND together.
  - **Order.** `createdAt` descending.
- **`total`** == the size of F.
- **Item shape.** Each item is the same `ProjectSummaryDto` the unpaged call returns, field for field.

**`GET /projects/summary/facets`** returns, for the user's whole scope (not the filtered list), the values present in the data:
- `directionIds`, `stages` and `projectMasterIds`: the distinct values in the unpaged summary.

The client applies today's dropdown rules to these exactly as it does now: hide `dir-admin`, order the stages by workflow, and list store entries whose id is present. Those rules stay in one place, pinned by the characterization tests.

The Phase 6 comparison harness checks both against the unpaged call for every user and a sample of filter combinations.

**Known quirk, decided 2026-10-30.**
- **What happens:** the UI rejects the whole list when any item has `projectMasterId: null`, which the API sends for a project without a master (`isProjectSummary` in `SIGAO-3/src/models/project.ts`), so `/daos` shows its error state.
- **Old path:** pinned by the characterization tests and kept.
- **New path (`PER_VIEW_DATA` on):** shows such projects like any other. This is the one intended behaviour difference between the paths.
- **Server contract:** unaffected; items keep `projectMasterId: null` as today.
