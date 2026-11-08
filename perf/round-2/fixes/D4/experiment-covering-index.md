# `GET /api/projectMasters` unloaded, 10 sequential requests per role after one warm-up

| role | status | bytes | ms median (min–max) |
|---|---:|---:|---|
| ADMIN | 200 | 2222782 | 49 (44–80) |
| SM | 200 | 192222 | 8 (8–9) |
| ST | 200 | 107209 | 6 (6–25) |
| CE | 200 | 94851 | 6 (6–7) |

## SQL statements matching `FROM _ProjectMasters_ AS` (since this check started)

```
execs|max_grant_kb|max_used_kb|avg_ms|avg_reads|stmt
-----|------------|-----------|------|---------|----
11|503552|6936|32|359|SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode
33|92880|608|3|277|SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode
```
