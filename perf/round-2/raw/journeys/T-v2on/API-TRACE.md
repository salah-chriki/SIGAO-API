# API trace — per endpoint

485 requests, 2370 SQL commands. Server ms = Kestrel request elapsed. SQL commands within a request ran sequentially unless counted as parallel.

| endpoint | n | server ms median / p95 | SQL cmds / req (median) | SQL ms / req (median) | parallel SQL | response bytes (median) |
|---|---:|---|---:|---:|---:|---:|
| `POST /api/auth/login` | 13 | 189 / 1,462 | 5 | 2 | 1 | – |
| `GET /api/projects/summary` | 27 | 22 / 106 | 5 | 13 | 2 | – |
| `GET /api/projectMasters` | 30 | 9 / 86 | 3 | 3 | 7 | – |
| `GET /api/notifications/my-notifications` | 30 | 14 / 74 | 5 | 3 | 4 | – |
| `GET /api/projects/recent-history` | 3 | 171 / 209 | 2 | 165 | 0 | – |
| `GET /api/projects/dashboard-projects` | 6 | 63 / 115 | 6 | 12 | 1 | – |
| `GET /api/projects/pending-action-projects` | 3 | 140 / 177 | 3 | 19 | 0 | – |
| `GET /api/documents/dao/{id}/consultations` | 93 | 3 / 10 | 6 | 0 | 8 | – |
| `GET /api/users` | 30 | 5 / 50 | 5 | 1 | 5 | – |
| `GET /api/projects/summary/facets` | 9 | 21 / 81 | 4 | 12 | 1 | – |
| `POST /api/documents/{id}/consultations` | 24 | 6 / 39 | 11 | 0 | 4 | – |
| `GET /api/projects/{id}/full` | 15 | 7 / 135 | 13 | 1 | 0 | – |
| `GET /api/projects/kpis` | 3 | 55 / 114 | 2 | 24 | 0 | – |
| `PATCH /api/projects/{id}` | 3 | 9 / 176 | 13 | 2 | 2 | – |
| `GET /api/documents/{id}/download` | 27 | 4 / 16 | 6 | 0 | 0 | 204800 |
| `GET /api/auth/password-status` | 57 | 1 / 2 | 2 | 0 | 0 | – |
| `GET /api/directions` | 31 | 2 / 19 | 3 | 0 | 1 | 0 |
| `GET /api/documents/dao/{id}` | 18 | 3 / 47 | 5 | 0 | 1 | – |
| `GET /api/divisions` | 30 | 2 / 10 | 3 | 0 | 0 | – |
| `POST /api/notifications` | 3 | 39 / 41 | 10 | 0 | 0 | – |
| `GET /api/auth/validate` | 21 | 2 / 3 | 4 | 0 | 0 | – |
| `POST /api/documents/upload` | 3 | 6 / 39 | 9 | 0 | 0 | – |
| `PUT /api/documents/{id}/replace-file` | 3 | 6 / 23 | 7 | 2 | 0 | – |
| `GET /api/projects/reference-check` | 3 | 4 / 10 | 2 | 2 | 0 | – |

## SQL statements by total time

| total ms | n | median ms | endpoint | statement (normalised, truncated) |
|---:|---:|---:|---|---|
| 477 | 3 | 165 | `/api/projects/recent-history` | `SELECT [p0].[Id], [p0].[Action], [p0].[ActionDate], [p0].[CreatedAt], [p0].[Details], [p0].[EndDate], [p0].[MarketId], [p0].[ProjectId], [p0].[Stage], [p0].[Timestamp], [p0].[UpdatedAt], [p0].[UserId], [u].[Id], [u].[Cre` |
| 237 | 9 | 26 | `/api/projects/summary` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d0].[Abbreviation] AS [DivisionAb` |
| 219 | 18 | 11 | `/api/projects/summary` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d0].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d1].[Abbreviation] AS [DivisionA` |
| 136 | 30 | 2 | `/api/notifications/my-notifications` | `SELECT [n].[Id], [n].[ActorId], [n].[CreatedAt], [n].[IsRead], [n].[Message], [n].[ProjectId], [n].[UpdatedAt], [n].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginA` |
| 121 | 9 | 13 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d].[Id], [` |
| 76 | 3 | 24 | `/api/projects/kpis` | `SELECT [p].[Id], [p].[DirectionId], [d].[Stage], ( SELECT COALESCE(SUM([l].[EstimatedBudget]), 0.0) FROM [Lots] AS [l] WHERE [d].[Id] IS NOT NULL AND [d].[Id] = [l].[DaoId]) AS [EstimatedBudget], 0 AS [RevisionsCount], [` |
| 75 | 21 | 3 | `/api/projectMasters` | `SELECT [p].[Id], [p].[CreatedAt], [p].[Description], [p].[DivisionId], [p].[ExpectedLaunchDate], [p].[Identifier], [p].[IsPpm], [p].[Nature], [p].[PassationMode], [p].[Priority], [p].[Title], [p].[UpdatedAt], [d0].[Id], ` |
| 72 | 3 | 24 | `/api/projects/summary/facets` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d0].[Abbreviation] AS [DivisionAb` |
| 65 | 6 | 10 | `/api/projects/summary/facets` | `SELECT [p].[Id], [p].[InitiatorId], [u].[FullName] AS [InitiatorName], [u].[Role] AS [InitiatorRole], [p].[DirectionId], [d0].[Abbreviation] AS [DirectionAbbreviation], [p].[DivisionId], [d1].[Abbreviation] AS [DivisionA` |
| 61 | 6 | 9 | `/api/projects/dashboard-projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [u].[FullName] AS [InitiatorName], [d0].[Id] AS [DaoId], [d0].[Title], [d0].[Stage], [d0].[Reference], [d0].[ExpectedLaunchDate] FROM [Projects] AS [` |
| 44 | 24 | 0 | `/api/documents/{id}/consultations` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; INSERT INTO [AuditLogs] ([Id], [Category], [Changes], [ClientIpAddress], [DurationMs], [ErrorCode], [ErrorMessage], [IsSecurityEvent], [Metadata], [Operation], [RequestId], ` |
| 41 | 30 | 1 | `/api/users` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 38 | 93 | 0 | `/api/documents/dao/{id}/consultations` | `SELECT [d].[Id], [d].[ConsultedAt], [d].[CreatedAt], [d].[DocumentId], [d].[FileVersion], [d].[Method], [d].[Stage], [d].[UpdatedAt], [d].[UserId], [d].[UserName], [d].[UserRole] FROM [DocumentConsultations] AS [d] WHERE` |
| 29 | 3 | 10 | `/api/projects/pending-action-projects` | `SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [d].[Id] AS [DaoId], [d].[Title], [d].[Stage] FROM [Projects] AS [p] LEFT JOIN [Daos] AS [d] ON [p].[Id] = [d].[ProjectId] WHERE [d].[Id] IS NOT NULL AND [d].[Stage] I` |
| 26 | 3 | 9 | `/api/projects/pending-action-projects` | `SELECT [l].[DaoId], [l].[Id], [l].[CreatedAt], [l].[MarketId], [m].[Stage], [m0].[SignedByST], [m0].[BudgetApproved] FROM [Lots] AS [l] LEFT JOIN [Markets] AS [m] ON [l].[MarketId] = [m].[Id] LEFT JOIN [MarketContracts] ` |
| 22 | 26 | 1 | `/api/auth/login` | `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [Users] SET [CreatedAt] = @p, [DirectionId] = @p, [DivisionId] = @p, [Email] = @p, [FailedLoginAttempts] = @p, [ForcePasswordChange] = @p, [FullName] = @p, [IsActive]` |
| 21 | 18 | 1 | `/api/projects/summary` | `SELECT [l].[DaoId], [l].[EstimatedBudget] FROM [Lots] AS [l] WHERE [l].[DaoId] IN ( SELECT [d].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450) '$') AS [d] )` |
| 20 | 13 | 0 | `/api/auth/login` | `SELECT TOP(1) [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[` |
| 19 | 9 | 2 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d].[Id], [d0].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d] ON [u].[DirectionId] = [d].[Id] ` |
| 16 | 21 | 1 | `/api/notifications/my-notifications` | `SELECT [d].[Id], [d].[CommissionTransmission], [d].[CreatedAt], [d].[DaoSigned], [d].[Description], [d].[ExpectedLaunchDate], [d].[IsPublished], [d].[Nature], [d].[PassationMode], [d].[Priority], [d].[ProjectId], [d].[Re` |
| 12 | 21 | 0 | `/api/users` | `SELECT [u0].[Id], [u0].[CreatedAt], [u0].[DirectionId], [u0].[DivisionId], [u0].[UpdatedAt], [u0].[UserId], [u].[Id], [d0].[Id], [d1].[Id] FROM [Users] AS [u] LEFT JOIN [Directions] AS [d0] ON [u].[DirectionId] = [d0].[I` |
| 12 | 30 | 0 | `/api/projects/{id}/full` | `SELECT [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[Passwor` |
| 11 | 6 | 1 | `/api/projects/dashboard-projects` | `SELECT [l].[DaoId], [l].[Id], [l].[CreatedAt], [l].[EstimatedBudget], [m].[Id] AS [MarketId], [m].[Stage] AS [MarketStage], [m0].[SignedByST], [m0].[SignedByHolder], [m0].[MarketApproved], [m0].[BudgetApproved] FROM [Lot` |
| 9 | 6 | 1 | `/api/projects/dashboard-projects` | `SELECT [r].[ReviewableId], [r].[Id] FROM [Revisions] AS [r] WHERE [r].[ReviewableType] = N'Dao' AND [r].[ReviewableId] IN ( SELECT [d].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450) '$') AS [d] )` |
| 9 | 21 | 0 | `/api/directions` | `SELECT [d].[Id], [d].[Abbreviation], [d].[CreatedAt], [d].[Name], [d].[Type], [d].[UpdatedAt] FROM [Directions] AS [d] WHERE EXISTS ( SELECT 1 FROM [Divisions] AS [d0] WHERE [d].[Id] = [d0].[DirectionId] AND [d0].[Id] IN` |
| 8 | 24 | 0 | `/api/projects/summary` | `SELECT [d].[DocumentableId] AS [ProjectId], COUNT(*) AS [Count] FROM [Documents] AS [d] WHERE [d].[DocumentableType] = N'Dao' AND [d].[DocumentableId] IN ( SELECT [i].[value] FROM OPENJSON(@p) WITH ([value] nvarchar(450)` |
| 8 | 3 | 2 | `/api/projects/{id}` | `SELECT TOP(1) [d].[Title] FROM [Daos] AS [d] WHERE [d].[Id] <> @p AND [d].[Reference] = @p` |
| 7 | 6 | 1 | `/api/projects/dashboard-projects` | `SELECT [p].[ProjectId], [p].[Id], [p].[CreatedAt], [p].[Timestamp], [p].[Action], [p].[Stage], [p].[ActionDate], [p].[EndDate] FROM [ProjectHistories] AS [p] WHERE [p].[ProjectId] IS NOT NULL AND [p].[ProjectId] IN ( SEL` |
| 7 | 15 | 0 | `/api/projects/{id}/full` | `SELECT [b].[Id], [b].[Amount], [b].[CompanyName], [b].[CreatedAt], [b].[ExecutionTimeframe], [b].[LotId], [b].[Observations], [b].[SubmissionDate], [b].[TaxId], [b].[UpdatedAt] FROM [Bids] AS [b] WHERE EXISTS ( SELECT 1 ` |
| 7 | 15 | 0 | `/api/projects/{id}/full` | `SELECT [r].[Id], [r].[Comment], [r].[CreatedAt], [r].[Date], [r].[From], [r].[ReviewableId], [r].[ReviewableType], [r].[Treated], [r].[UpdatedAt], [r].[UserId], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[Division` |

## Repeated statements within one request (N+1 candidates)
