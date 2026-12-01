# `GET /api/projectMasters` unloaded, 10 sequential requests per role after one warm-up

| role | status | bytes | ms median (min–max) |
|---|---:|---:|---|
| ADMIN | 200 | 2222782 | 50 (47–77) |
| SM | 200 | 192222 | 8 (8–9) |
| ST | 200 | 107209 | 7 (6–7) |
| CE | 200 | 94851 | 6 (6–13) |

## SQL statements matching `SELECT` (since this check started)

```
execs|max_grant_kb|max_used_kb|avg_ms|avg_reads|stmt
-----|------------|-----------|------|---------|----
11|503552|6936|35|372|SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode
33|92880|608|4|290|SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode
44|0|0|0|2|SELECT CASE      WHEN EXISTS (          SELECT 1          FROM [Users] AS [u]          WHERE [u].[Id] = @__userId_0 AND [u].[IsActive] = CAST(1 AS bit)) THEN CA
33|0|0|0|4|SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[UpdatedAt], [u].[UserId]  FROM [UserProjectAccess] AS [u]  WHERE [u].[UserId] = @__u
4|0|0|0|19|SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName],
4|0|0|0|24|SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [s].[Id], [s].[Id0], [s].[Id1]  FROM (      SELECT T
4|0|0|0|22|SELECT [u1].[Id], [u1].[CreatedAt], [u1].[IsGranted], [u1].[Permission], [u1].[UpdatedAt], [u1].[UserId], [s0].[Id], [s0].[Id0], [s0].[Id1]  FROM (      SELECT 
```
