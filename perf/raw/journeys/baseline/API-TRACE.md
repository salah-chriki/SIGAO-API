# API trace — per endpoint

624 requests, 1792 SQL commands. Server ms = Kestrel request elapsed. SQL commands within a request ran sequentially unless counted as parallel.

| endpoint | n | server ms median / p95 | SQL cmds / req (median) | SQL ms / req (median) | parallel SQL | response bytes (median) |
|---|---:|---|---:|---:|---:|---:|
| `GET /api/projects` | 64 | 203 / 2,537 | 6 | 57 | 9 | – |
| `GET /api/projects/summary` | 18 | 195 / 2,076 | 6 | 58 | 4 | – |
| `GET /api/notifications/my-notifications` | 54 | 158 / 252 | 6 | 52 | 6 | – |
| `POST /api/auth/login` | 24 | 197 / 623 | 5 | 2 | 2 | – |
| `GET /api/projectMasters` | 54 | 9 / 145 | 2 | 4 | 4 | – |
| `GET /api/projects/recent-history` | 6 | 160 / 186 | 1 | 158 | 0 | – |
| `GET /api/users` | 54 | 3 / 28 | 4 | 1 | 7 | – |
| `GET /api/projects/kpis` | 6 | 37 / 77 | 1 | 24 | 0 | – |
| `PATCH /api/projects/{id}` | 10 | 6 / 184 | 6 | 1 | 3 | – |
| `GET /api/documents/{id}/download` | 43 | 2 / 15 | 1 | 0 | 0 | 204800 |
| `GET /api/auth/password-status` | 101 | 1 / 2 | 1 | 0 | 0 | – |
| `GET /api/directions` | 54 | 2 / 10 | 2 | 0 | 1 | – |
| `GET /api/auth/validate` | 36 | 2 / 9 | 3 | 0 | 2 | – |
| `GET /api/documents/dao/{id}` | 26 | 2 / 13 | 1 | 1 | 0 | – |
| `POST /api/notifications` | 10 | 5 / 53 | 6 | 1 | 2 | – |
| `GET /api/divisions` | 54 | 1 / 4 | 2 | 0 | 1 | – |
| `POST /api/documents/upload` | 6 | 5 / 70 | 3 | 1 | 0 | – |
| `HEAD /` | 1 | 50 / 50 | 0 | 0 | 0 | – |
| `GET /favicon.ico` | 1 | 3 / 3 | 0 | 0 | 0 | 0 |
| `GET /` | 2 | 0 / 2 | 0 | 0 | 0 | – |

## SQL statements by total time

| total ms | n | median ms | endpoint | statement (normalised, truncated) |
|---:|---:|---:|---|---|
| 2,239 | 64 | 19 | `/api/projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt], [p0].[Id], [p0].[CreatedAt], [p0].[Description], [p0].[DivisionId], [p0].[ExpectedLaunchDa` |
| 1,740 | 64 | 33 | `/api/projects` | `SELECT [p].[Id], [p].[Action], [p].[ActionDate], [p].[CreatedAt], [p].[Details], [p].[EndDate], [p].[MarketId], [p].[ProjectId], [p].[Stage], [p].[Timestamp], [p].[UpdatedAt], [p].[UserId], [u].[Id], [u].[CreatedAt], [u]` |
| 1,334 | 42 | 34 | `/api/notifications/my-notifications` | `SELECT [p].[Id], [p].[Action], [p].[ActionDate], [p].[CreatedAt], [p].[Details], [p].[EndDate], [p].[MarketId], [p].[ProjectId], [p].[Stage], [p].[Timestamp], [p].[UpdatedAt], [p].[UserId], [u].[Id], [u].[CreatedAt], [u]` |
| 958 | 6 | 158 | `/api/projects/recent-history` | `SELECT [p0].[Id], [p0].[Action], [p0].[ActionDate], [p0].[CreatedAt], [p0].[Details], [p0].[EndDate], [p0].[MarketId], [p0].[ProjectId], [p0].[Stage], [p0].[Timestamp], [p0].[UpdatedAt], [p0].[UserId], [u].[Id], [u].[Cre` |
| 813 | 42 | 19 | `/api/notifications/my-notifications` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt], [p0].[Id], [p0].[CreatedAt], [p0].[Description], [p0].[DivisionId], [p0].[ExpectedLaunchDa` |
| 801 | 18 | 19 | `/api/projects/summary` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt], [p0].[Id], [p0].[CreatedAt], [p0].[Description], [p0].[DivisionId], [p0].[ExpectedLaunchDa` |
| 384 | 18 | 23 | `/api/projects/summary` | `SELECT [p].[Id], [p].[Action], [p].[ActionDate], [p].[CreatedAt], [p].[Details], [p].[EndDate], [p].[MarketId], [p].[ProjectId], [p].[Stage], [p].[Timestamp], [p].[UpdatedAt], [p].[UserId], [u].[Id], [u].[CreatedAt], [u]` |
| 355 | 54 | 3 | `/api/notifications/my-notifications` | `SELECT [n].[Id], [n].[ActorId], [n].[CreatedAt], [n].[IsRead], [n].[Message], [n].[ProjectId], [n].[UpdatedAt], [n].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginA` |
| 283 | 64 | 1 | `/api/projects` | `SELECT [l].[Id], [l].[AwardedBidId], [l].[CreatedAt], [l].[DaoId], [l].[Description], [l].[EstimatedBudget], [l].[LotNumber], [l].[MarketId], [l].[Title], [l].[UpdatedAt], [m].[Id], [m].[CreatedAt], [m].[Reference], [m].` |
| 194 | 48 | 1 | `/api/auth/login` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [Users] SET [CreatedAt] = @p, [DirectionId] = @p, [DivisionId] = @p, [Email] = @p, [FailedLoginAttempts] = @p, [ForcePasswordChange] = @p, [FullName] = @p, [IsActive]` |
| 194 | 64 | 1 | `/api/projects` | `SELECT [r].[Id], [r].[Comment], [r].[CreatedAt], [r].[Date], [r].[From], [r].[ReviewableId], [r].[ReviewableType], [r].[Treated], [r].[UpdatedAt], [r].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[Division` |
| 175 | 12 | 13 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d].[Id], [` |
| 170 | 42 | 3 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d0].[Id], ` |
| 155 | 6 | 24 | `/api/projects/kpis` | `SELECT [p].[Id], [p].[DirectionId], [d].[Stage], ( SELECT COALESCE(SUM([l].[EstimatedBudget]), 0.0) FROM [Lots] AS [l] WHERE [d].[Id] IS NOT NULL AND [d].[Id] = [l].[DaoId]) AS [EstimatedBudget], 0 AS [RevisionsCount], [` |
| 107 | 18 | 1 | `/api/projects/summary` | `SELECT [l].[Id], [l].[AwardedBidId], [l].[CreatedAt], [l].[DaoId], [l].[Description], [l].[EstimatedBudget], [l].[LotNumber], [l].[MarketId], [l].[Title], [l].[UpdatedAt], [m].[Id], [m].[CreatedAt], [m].[Reference], [m].` |
| 79 | 54 | 1 | `/api/users` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 69 | 52 | 1 | `/api/projects` | `SELECT [b].[Id], [b].[Amount], [b].[CompanyName], [b].[CreatedAt], [b].[ExecutionTimeframe], [b].[LotId], [b].[Observations], [b].[SubmissionDate], [b].[TaxId], [b].[UpdatedAt] FROM [Bids] AS [b] WHERE EXISTS ( SELECT 1 ` |
| 56 | 18 | 1 | `/api/projects/summary` | `SELECT [d].[DocumentableId] AS [ProjectId], COUNT(*) AS [Count] FROM [Documents] AS [d] WHERE [d].[DocumentableType] = N'Dao' AND [d].[DocumentableId] IN ( SELECT [i].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450)` |
| 42 | 42 | 1 | `/api/notifications/my-notifications` | `SELECT [l].[Id], [l].[AwardedBidId], [l].[CreatedAt], [l].[DaoId], [l].[Description], [l].[EstimatedBudget], [l].[LotNumber], [l].[MarketId], [l].[Title], [l].[UpdatedAt], [m].[Id], [m].[CreatedAt], [m].[Reference], [m].` |
| 42 | 42 | 1 | `/api/notifications/my-notifications` | `SELECT [b].[Id], [b].[Amount], [b].[CompanyName], [b].[CreatedAt], [b].[ExecutionTimeframe], [b].[LotId], [b].[Observations], [b].[SubmissionDate], [b].[TaxId], [b].[UpdatedAt] FROM [Bids] AS [b] WHERE EXISTS ( SELECT 1 ` |
| 32 | 24 | 0 | `/api/auth/login` | `SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[` |
| 31 | 42 | 0 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[I` |
| 28 | 12 | 2 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d].[Id], [d0].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d] ON [u].[DirectionId] = [d].[Id] ` |
| 22 | 42 | 0 | `/api/directions` | `SELECT [d].[Id], [d].[Abbreviation], [d].[CreatedAt], [d].[Name], [d].[Type], [d].[UpdatedAt] FROM [Directions] AS [d] WHERE EXISTS ( SELECT 1 FROM [Divisions] AS [d0] WHERE [d].[Id] = [d0].[DirectionId] AND [d0].[Id] IN` |
| 20 | 42 | 0 | `/api/users` | `SELECT [u1].[Id], [u1].[CreatedAt], [u1].[IsGranted], [u1].[Permission], [u1].[UpdatedAt], [u1].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[Id]` |
| 18 | 26 | 1 | `/api/documents/dao/{id}` | `SELECT [d].[Id], [d].[Category], [d].[CreatedAt], [d].[Description], [d].[DocumentableId], [d].[DocumentableType], [d].[Name], [d].[Size], [d].[Type], [d].[UpdatedAt], [d].[UploadedBy], [d].[Url] FROM [Documents] AS [d] ` |
| 13 | 10 | 0 | `/api/projects/{id}` | `SELECT TOP(1) [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt], [p0].[Id], [p0].[CreatedAt], [p0].[Description], [p0].[DivisionId], [p0].[ExpectedL` |
| 12 | 36 | 0 | `/api/auth/validate` | `SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[` |
| 12 | 12 | 1 | `/api/projects/summary` | `SELECT [b].[Id], [b].[Amount], [b].[CompanyName], [b].[CreatedAt], [b].[ExecutionTimeframe], [b].[LotId], [b].[Observations], [b].[SubmissionDate], [b].[TaxId], [b].[UpdatedAt] FROM [Bids] AS [b] WHERE EXISTS ( SELECT 1 ` |
| 12 | 10 | 1 | `/api/projects/{id}` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [Projects] SET [CreatedAt] = @p, [DirectionId] = @p, [DivisionId] = @p, [InitiatorId] = @p, [ProjectMasterId] = @p, [UpdatedAt] = @p OUTPUT 1 WHERE [Id] = @p;` |

## Repeated statements within one request (N+1 candidates)
