# `GET /api/projects/summary/facets` unloaded, 10 sequential requests per role after one warm-up

| role | status | bytes | ms median (min–max) |
|---|---:|---:|---|
| ADMIN | 200 | 120333 | 61 (58–79) |
| SM | 200 | 10630 | 20 (19–22) |
| ST | 200 | 6265 | 17 (16–18) |
| CE | 200 | 4843 | 16 (15–17) |

## SQL statements matching `SELECT` (since this check started)

```
execs|max_grant_kb|max_used_kb|avg_ms|avg_reads|stmt
-----|------------|-----------|------|---------|----
11|212680|8264|45|1178|SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d].[Abbreviation] AS [DirectionAbbrevi
33|154992|2720|12|1173|SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d0].[Abbreviation] AS [DirectionAbbrev
33|1024|64|2|2774|SELECT [l].[DaoId], [l].[EstimatedBudget]  FROM [Lots] AS [l]  WHERE [l].[DaoId] IN (      SELECT [d].[value]      FROM OPENJSON(@__daoIds_0) WITH ([value] nvar
11|0|0|5|967|SELECT [l].[DaoId], [l].[EstimatedBudget]  FROM [Lots] AS [l]
44|0|0|0|2|SELECT CASE      WHEN EXISTS (          SELECT 1          FROM [Users] AS [u]          WHERE [u].[Id] = @__userId_0 AND [u].[IsActive] = CAST(1 AS bit)) THEN CA
33|0|0|0|4|SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[UpdatedAt], [u].[UserId]  FROM [UserProjectAccess] AS [u]  WHERE [u].[UserId] = @__u
4|0|0|0|19|SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName],
4|0|0|0|24|SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [s].[Id], [s].[Id0], [s].[Id1]  FROM (      SELECT T
4|0|0|0|22|SELECT [u1].[Id], [u1].[CreatedAt], [u1].[IsGranted], [u1].[Permission], [u1].[UpdatedAt], [u1].[UserId], [s0].[Id], [s0].[Id0], [s0].[Id1]  FROM (      SELECT 
```
