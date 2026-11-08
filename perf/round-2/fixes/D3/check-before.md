# `GET /api/projects/recent-history` unloaded, 20 sequential requests per role after one warm-up

| role | status | bytes | ms median (min–max) |
|---|---:|---:|---|
| ADMIN | 200 | 2566 | 143 (136–160) |
| SM | 200 | 2 | 146 (140–172) |
| ST | 200 | 2 | 147 (139–185) |
| CE | 200 | 557 | 145 (138–159) |

## SQL statements matching `ProjectHistories` (since this check started)

```
execs|max_grant_kb|max_used_kb|avg_ms|avg_reads|stmt
-----|------------|-----------|------|---------|----
84|873320|57976|143|10859|SELECT [p0].[Id], [p0].[Action], [p0].[ActionDate], [p0].[CreatedAt], [p0].[Details], [p0].[EndDate], [p0].[MarketId], [p0].[ProjectId], [p0].[Stage], [p0].[Tim
```
