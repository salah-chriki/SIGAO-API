# API trace — per endpoint

526 requests, 1675 SQL commands. Server ms = Kestrel request elapsed. SQL commands within a request ran sequentially unless counted as parallel.

| endpoint | n | server ms median / p95 | SQL cmds / req (median) | SQL ms / req (median) | parallel SQL | response bytes (median) |
|---|---:|---|---:|---:|---:|---:|
| `GET /api/projects` | 54 | 194 / 2,474 | 11 | 36 | 13 | – |
| `POST /api/auth/login` | 21 | 195 / 697 | 5 | 2 | 1 | – |
| `GET /api/projectMasters` | 48 | 10 / 116 | 2 | 5 | 2 | – |
| `GET /api/notifications/my-notifications` | 48 | 16 / 62 | 4 | 3 | 8 | – |
| `GET /api/projects/summary` | 18 | 23 / 187 | 4 | 14 | 3 | – |
| `GET /api/projects/recent-history` | 6 | 163 / 209 | 1 | 162 | 0 | – |
| `GET /api/users` | 48 | 4 / 59 | 4 | 1 | 5 | – |
| `GET /api/projects/kpis` | 6 | 37 / 88 | 1 | 26 | 0 | – |
| `PATCH /api/projects/{id}` | 6 | 5 / 183 | 6 | 2 | 1 | – |
| `GET /api/auth/password-status` | 84 | 1 / 2 | 1 | 0 | 0 | – |
| `GET /api/documents/{id}/download` | 27 | 2 / 21 | 1 | 0 | 0 | 204800 |
| `GET /api/directions` | 48 | 2 / 3 | 2 | 0 | 2 | – |
| `GET /api/auth/validate` | 30 | 2 / 3 | 3 | 0 | 0 | – |
| `GET /api/divisions` | 48 | 1 / 3 | 2 | 0 | 0 | – |
| `POST /api/documents/upload` | 6 | 4 / 63 | 3 | 1 | 3 | – |
| `POST /api/notifications` | 6 | 6 / 54 | 6 | 1 | 3 | – |
| `GET /api/documents/dao/{id}` | 18 | 1 / 46 | 1 | 0 | 0 | – |
| `GET /` | 2 | 3 / 51 | 0 | 0 | 0 | – |
| `HEAD /` | 1 | 41 / 41 | 0 | 0 | 0 | – |
| `GET /favicon.ico` | 1 | 1 / 1 | 0 | 0 | 0 | 0 |

## SQL statements by total time

| total ms | n | median ms | endpoint | statement (normalised, truncated) |
|---:|---:|---:|---|---|
| 1,457 | 54 | 27 | `/api/projects` | `SELECT [p].[Id], [p].[Action], [p].[ActionDate], [p].[CreatedAt], [p].[Details], [p].[EndDate], [p].[MarketId], [p].[ProjectId], [p].[Stage], [p].[Timestamp], [p].[UpdatedAt], [p].[UserId], [u].[Id], [u].[CreatedAt], [u]` |
| 987 | 6 | 162 | `/api/projects/recent-history` | `SELECT [p0].[Id], [p0].[Action], [p0].[ActionDate], [p0].[CreatedAt], [p0].[Details], [p0].[EndDate], [p0].[MarketId], [p0].[ProjectId], [p0].[Stage], [p0].[Timestamp], [p0].[UpdatedAt], [p0].[UserId], [u].[Id], [u].[Cre` |
| 245 | 54 | 1 | `/api/projects` | `SELECT [l].[Id], [l].[AwardedBidId], [l].[CreatedAt], [l].[DaoId], [l].[Description], [l].[EstimatedBudget], [l].[LotNumber], [l].[MarketId], [l].[Title], [l].[UpdatedAt], [m].[Id], [m].[CreatedAt], [m].[Reference], [m].` |
| 210 | 48 | 2 | `/api/notifications/my-notifications` | `SELECT [n].[Id], [n].[ActorId], [n].[CreatedAt], [n].[IsRead], [n].[Message], [n].[ProjectId], [n].[UpdatedAt], [n].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginA` |
| 187 | 6 | 28 | `/api/projects/summary` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d0].[Abbreviation] AS [DivisionAb` |
| 181 | 12 | 14 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d].[Id], [` |
| 168 | 54 | 1 | `/api/projects` | `SELECT [r].[Id], [r].[Comment], [r].[CreatedAt], [r].[Date], [r].[From], [r].[ReviewableId], [r].[ReviewableType], [r].[Treated], [r].[UpdatedAt], [r].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[Division` |
| 165 | 6 | 26 | `/api/projects/kpis` | `SELECT [p].[Id], [p].[DirectionId], [d].[Stage], ( SELECT COALESCE(SUM([l].[EstimatedBudget]), 0.0) FROM [Lots] AS [l] WHERE [d].[Id] IS NOT NULL AND [d].[Id] = [l].[DaoId]) AS [EstimatedBudget], 0 AS [RevisionsCount], [` |
| 156 | 36 | 4 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d0].[Id], ` |
| 153 | 12 | 11 | `/api/projects/summary` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d0].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d1].[Abbreviation] AS [DivisionA` |
| 106 | 42 | 1 | `/api/auth/login` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [Users] SET [CreatedAt] = @p, [DirectionId] = @p, [DivisionId] = @p, [Email] = @p, [FailedLoginAttempts] = @p, [ForcePasswordChange] = @p, [FullName] = @p, [IsActive]` |
| 89 | 42 | 2 | `/api/projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt] FROM [Projects] AS [p] WHERE [p].[DivisionId] IS NOT NULL AND [p].[DivisionId] IN ( SELECT ` |
| 59 | 48 | 1 | `/api/users` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 50 | 18 | 1 | `/api/projects/summary` | `SELECT [d].[DocumentableId] AS [ProjectId], COUNT(*) AS [Count] FROM [Documents] AS [d] WHERE [d].[DocumentableType] = N'Dao' AND [d].[DocumentableId] IN ( SELECT [i].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450)` |
| 48 | 42 | 1 | `/api/projects` | `SELECT [b].[Id], [b].[Amount], [b].[CompanyName], [b].[CreatedAt], [b].[ExecutionTimeframe], [b].[LotId], [b].[Observations], [b].[SubmissionDate], [b].[TaxId], [b].[UpdatedAt] FROM [Bids] AS [b] WHERE EXISTS ( SELECT 1 ` |
| 47 | 54 | 0 | `/api/projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt] FROM [Projec` |
| 42 | 12 | 3 | `/api/projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt] FROM [Projects] AS [p] ORDER BY [p].[CreatedAt] DESC` |
| 37 | 21 | 0 | `/api/auth/login` | `SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[` |
| 36 | 54 | 1 | `/api/projects` | `SELECT [d].[Id], [d].[CommissionTransmission], [d].[CreatedAt], [d].[DaoSigned], [d].[Description], [d].[ExpectedLaunchDate], [d].[IsPublished], [d].[Nature], [d].[PassationMode], [d].[Priority], [d].[ProjectId], [d].[Re` |
| 30 | 36 | 1 | `/api/notifications/my-notifications` | `SELECT [d].[Id], [d].[CommissionTransmission], [d].[CreatedAt], [d].[DaoSigned], [d].[Description], [d].[ExpectedLaunchDate], [d].[IsPublished], [d].[Nature], [d].[PassationMode], [d].[Priority], [d].[ProjectId], [d].[Re` |
| 28 | 12 | 2 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d].[Id], [d0].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d] ON [u].[DirectionId] = [d].[Id] ` |
| 25 | 84 | 0 | `/api/auth/password-status` | `SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[` |
| 17 | 54 | 0 | `/api/projects` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 15 | 36 | 0 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[I` |
| 15 | 12 | 1 | `/api/projects/summary` | `SELECT [l].[DaoId], [l].[EstimatedBudget] FROM [Lots] AS [l] WHERE [l].[DaoId] IN ( SELECT [d].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450) '$') AS [d] )` |
| 9 | 36 | 0 | `/api/directions` | `SELECT [d].[Id], [d].[Abbreviation], [d].[CreatedAt], [d].[Name], [d].[Type], [d].[UpdatedAt] FROM [Directions] AS [d] WHERE EXISTS ( SELECT 1 FROM [Divisions] AS [d0] WHERE [d].[Id] = [d0].[DirectionId] AND [d0].[Id] IN` |
| 8 | 6 | 1 | `/api/projects/{id}` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [Projects] SET [CreatedAt] = @p, [DirectionId] = @p, [DivisionId] = @p, [InitiatorId] = @p, [ProjectMasterId] = @p, [UpdatedAt] = @p OUTPUT 1 WHERE [Id] = @p;` |
| 8 | 6 | 0 | `/api/notifications` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 7 | 54 | 0 | `/api/projects` | `SELECT [d].[Id], [d].[Abbreviation], [d].[CreatedAt], [d].[DirectionId], [d].[Name], [d].[Type], [d].[UpdatedAt] FROM [Divisions] AS [d] WHERE [d].[Id] IN ( SELECT [d0].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(45` |
| 7 | 36 | 0 | `/api/users` | `SELECT [u1].[Id], [u1].[CreatedAt], [u1].[IsGranted], [u1].[Permission], [u1].[UpdatedAt], [u1].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[Id]` |

## Repeated statements within one request (N+1 candidates)
