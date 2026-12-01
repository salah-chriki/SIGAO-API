# API trace — per endpoint

311 requests, 1263 SQL commands. Server ms = Kestrel request elapsed. SQL commands within a request ran sequentially unless counted as parallel.

| endpoint | n | server ms median / p95 | SQL cmds / req (median) | SQL ms / req (median) | parallel SQL | response bytes (median) |
|---|---:|---|---:|---:|---:|---:|
| `POST /api/auth/login` | 13 | 188 / 1,356 | 5 | 2 | 0 | – |
| `GET /api/projects/summary` | 27 | 20 / 120 | 5 | 12 | 2 | – |
| `GET /api/notifications/my-notifications` | 27 | 18 / 96 | 5 | 3 | 10 | – |
| `GET /api/projectMasters` | 27 | 9 / 74 | 3 | 3 | 5 | – |
| `GET /api/projects/recent-history` | 3 | 177 / 192 | 2 | 169 | 0 | – |
| `GET /api/projects/dashboard-projects` | 6 | 48 / 115 | 6 | 12 | 1 | – |
| `GET /api/projects/pending-action-projects` | 3 | 119 / 163 | 3 | 20 | 0 | – |
| `GET /api/projects/summary/facets` | 9 | 20 / 81 | 4 | 12 | 1 | – |
| `GET /api/users` | 27 | 5 / 49 | 5 | 1 | 2 | – |
| `PATCH /api/projects/{id}` | 3 | 9 / 189 | 11 | 3 | 1 | – |
| `GET /api/projects/{id}/full` | 12 | 6 / 132 | 13 | 0 | 0 | – |
| `GET /api/projects/kpis` | 3 | 50 / 108 | 2 | 25 | 0 | – |
| `GET /api/auth/password-status` | 48 | 1 / 2 | 2 | 0 | 0 | – |
| `GET /api/directions` | 28 | 2 / 17 | 3 | 0 | 0 | 0 |
| `GET /api/documents/{id}/download` | 12 | 5 / 29 | 6 | 0 | 0 | 204800 |
| `POST /api/documents/upload` | 3 | 7 / 67 | 8 | 1 | 0 | – |
| `GET /api/divisions` | 27 | 2 / 9 | 3 | 0 | 1 | – |
| `GET /api/documents/dao/{id}` | 9 | 3 / 42 | 5 | 0 | 0 | – |
| `GET /api/auth/validate` | 18 | 2 / 34 | 4 | 0 | 0 | – |
| `POST /api/notifications` | 3 | 7 / 46 | 10 | 0 | 0 | – |
| `GET /api/projects/reference-check` | 3 | 5 / 15 | 2 | 3 | 0 | – |

## SQL statements by total time

| total ms | n | median ms | endpoint | statement (normalised, truncated) |
|---:|---:|---:|---|---|
| 494 | 3 | 169 | `/api/projects/recent-history` | `SELECT [p0].[Id], [p0].[Action], [p0].[ActionDate], [p0].[CreatedAt], [p0].[Details], [p0].[EndDate], [p0].[MarketId], [p0].[ProjectId], [p0].[Stage], [p0].[Timestamp], [p0].[UpdatedAt], [p0].[UserId], [u].[Id], [u].[Cre` |
| 438 | 27 | 2 | `/api/notifications/my-notifications` | `SELECT [n].[Id], [n].[ActorId], [n].[CreatedAt], [n].[IsRead], [n].[Message], [n].[ProjectId], [n].[UpdatedAt], [n].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginA` |
| 265 | 9 | 28 | `/api/projects/summary` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d0].[Abbreviation] AS [DivisionAb` |
| 202 | 18 | 11 | `/api/projects/summary` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d0].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d1].[Abbreviation] AS [DivisionA` |
| 120 | 9 | 12 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d].[Id], [` |
| 81 | 3 | 27 | `/api/projects/summary/facets` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d0].[Abbreviation] AS [DivisionAb` |
| 76 | 3 | 25 | `/api/projects/kpis` | `SELECT [p].[Id], [p].[DirectionId], [d].[Stage], ( SELECT COALESCE(SUM([l].[EstimatedBudget]), 0.0) FROM [Lots] AS [l] WHERE [d].[Id] IS NOT NULL AND [d].[Id] = [l].[DaoId]) AS [EstimatedBudget], 0 AS [RevisionsCount], [` |
| 69 | 6 | 11 | `/api/projects/summary/facets` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d0].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d1].[Abbreviation] AS [DivisionA` |
| 61 | 26 | 1 | `/api/auth/login` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [Users] SET [CreatedAt] = @p, [DirectionId] = @p, [DivisionId] = @p, [Email] = @p, [FailedLoginAttempts] = @p, [ForcePasswordChange] = @p, [FullName] = @p, [IsActive]` |
| 61 | 6 | 9 | `/api/projects/dashboard-projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [u].[FullName] AS [InitiatorName], [d0].[Id] AS [DaoId], [d0].[Title], [d0].[Stage], [d0].[Reference], [d0].[ExpectedLaunchDate] FROM [Projects] AS [` |
| 60 | 18 | 3 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d0].[Id], ` |
| 35 | 27 | 1 | `/api/users` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 30 | 3 | 10 | `/api/projects/pending-action-projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [d].[Id] AS [DaoId], [d].[Title], [d].[Stage] FROM [Projects] AS [p] LEFT JOIN [Daos] AS [d] ON [p].[Id] = [d].[ProjectId] WHERE [d].[Id] IS NOT NULL AND [d].[Stage] I` |
| 24 | 3 | 8 | `/api/projects/pending-action-projects` | `SELECT [l].[DaoId], [l].[Id], [l].[CreatedAt], [l].[MarketId], [m].[Stage], [m0].[SignedByST], [m0].[BudgetApproved] FROM [Lots] AS [l] LEFT JOIN [Markets] AS [m] ON [l].[MarketId] = [m].[Id] LEFT JOIN [MarketContracts] ` |
| 21 | 13 | 0 | `/api/auth/login` | `SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[` |
| 21 | 18 | 1 | `/api/projects/summary` | `SELECT [l].[DaoId], [l].[EstimatedBudget] FROM [Lots] AS [l] WHERE [l].[DaoId] IN ( SELECT [d].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450) '$') AS [d] )` |
| 20 | 9 | 2 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d].[Id], [d0].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d] ON [u].[DirectionId] = [d].[Id] ` |
| 16 | 18 | 1 | `/api/notifications/my-notifications` | `SELECT [d].[Id], [d].[CommissionTransmission], [d].[CreatedAt], [d].[DaoSigned], [d].[Description], [d].[ExpectedLaunchDate], [d].[IsPublished], [d].[Nature], [d].[PassationMode], [d].[Priority], [d].[ProjectId], [d].[Re` |
| 11 | 6 | 1 | `/api/projects/dashboard-projects` | `SELECT [l].[DaoId], [l].[Id], [l].[CreatedAt], [l].[EstimatedBudget], [m].[Id] AS [MarketId], [m].[Stage] AS [MarketStage], [m0].[SignedByST], [m0].[SignedByHolder], [m0].[MarketApproved], [m0].[BudgetApproved] FROM [Lot` |
| 10 | 18 | 0 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[I` |
| 10 | 24 | 0 | `/api/projects/summary` | `SELECT [d].[DocumentableId] AS [ProjectId], COUNT(*) AS [Count] FROM [Documents] AS [d] WHERE [d].[DocumentableType] = N'Dao' AND [d].[DocumentableId] IN ( SELECT [i].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450)` |
| 10 | 3 | 3 | `/api/projects/reference-check` | `SELECT TOP(1) [d].[Title] FROM [Daos] AS [d] WHERE [d].[ProjectId] <> @p AND [d].[Reference] = @p` |
| 8 | 18 | 0 | `/api/directions` | `SELECT [d].[Id], [d].[Abbreviation], [d].[CreatedAt], [d].[Name], [d].[Type], [d].[UpdatedAt] FROM [Directions] AS [d] WHERE EXISTS ( SELECT 1 FROM [Divisions] AS [d0] WHERE [d].[Id] = [d0].[DirectionId] AND [d0].[Id] IN` |
| 8 | 3 | 2 | `/api/projects/{id}` | `SELECT TOP(1) [d].[Title] FROM [Daos] AS [d] WHERE [d].[Id] <> @p AND [d].[Reference] = @p` |
| 7 | 24 | 0 | `/api/projects/{id}/full` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 6 | 6 | 1 | `/api/projects/dashboard-projects` | `SELECT [p].[ProjectId], [p].[Id], [p].[CreatedAt], [p].[Timestamp], [p].[Action], [p].[Stage], [p].[ActionDate], [p].[EndDate] FROM [ProjectHistories] AS [p] WHERE [p].[ProjectId] IS NOT NULL AND [p].[ProjectId] IN ( SEL` |
| 6 | 18 | 0 | `/api/users` | `SELECT [u1].[Id], [u1].[CreatedAt], [u1].[IsGranted], [u1].[Permission], [u1].[UpdatedAt], [u1].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[Id]` |
| 6 | 6 | 1 | `/api/projects/summary/facets` | `SELECT [l].[DaoId], [l].[EstimatedBudget] FROM [Lots] AS [l] WHERE [l].[DaoId] IN ( SELECT [d].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450) '$') AS [d] )` |
| 6 | 12 | 0 | `/api/projects/{id}/full` | `SELECT [b].[Id], [b].[Amount], [b].[CompanyName], [b].[CreatedAt], [b].[ExecutionTimeframe], [b].[LotId], [b].[Observations], [b].[SubmissionDate], [b].[TaxId], [b].[UpdatedAt] FROM [Bids] AS [b] WHERE EXISTS ( SELECT 1 ` |
| 6 | 12 | 0 | `/api/projects/{id}/full` | `SELECT [r].[Id], [r].[Comment], [r].[CreatedAt], [r].[Date], [r].[From], [r].[ReviewableId], [r].[ReviewableType], [r].[Treated], [r].[UpdatedAt], [r].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[Division` |

## Repeated statements within one request (N+1 candidates)
