# `GET /api/projectMasters` unloaded, 10 sequential requests per role after one warm-up

| role | status | bytes | ms median (min–max) |
|---|---:|---:|---|
| ADMIN | 200 | 2222782 | 27 (24–62) |
| SM | 200 | 192222 | 8 (6–8) |
| ST | 200 | 107209 | 6 (5–6) |
| CE | 200 | 94851 | 6 (5–6) |

## SQL statements matching `FROM _ProjectMasters_ AS` (since this check started)

```
execs|max_grant_kb|max_used_kb|avg_ms|avg_reads|stmt
-----|------------|-----------|------|---------|----
11|0|0|15|263|SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode
33|16816|336|3|263|SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode
```
