SELECT [p].[Id], [p].[CreatedAt], [p].[DirectionId], [p].[DivisionId], [p].[InitiatorId], [p].[ProjectMasterId], [p].[UpdatedAt], [p0].[Id], [p0].[CreatedAt], [p0].[Description], [p0].[DivisionId], [p0].[ExpectedLaunchDate], [p0].[Identifier], [p0].[IsPpm], [p0].[Nature], [p0].[PassationMode], [p0].[Priority], [p0].[Title], [p0].[UpdatedAt], [d0].[Id], [d0].[CommissionTransmission], [d0].[CreatedAt], [d0].[DaoSigned], [d0].[Description], [d0].[ExpectedLaunchDate], [d0].[IsPublished], [d0].[Nature], [d0].[PassationMode], [d0].[Priority], [d0].[ProjectId], [d0].[Reference], [d0].[Stage], [d0].[Title], [d0].[UpdatedAt], [u].[Id], [u].[CreatedAt], [u].[DirectionId], [u].[DivisionId], [u].[Email], [u].[FailedLoginAttempts], [u].[ForcePasswordChange], [u].[FullName], [u].[IsActive], [u].[LastLoginAt], [u].[LockedUntil], [u].[PasswordHash], [u].[PasswordLastChangedAt], [u].[PasswordResetToken], [u].[PasswordResetTokenExpiry], [u].[Role], [u].[UpdatedAt], [d1].[Id], [d1].[Abbreviation], [d1].[CreatedAt], [d1].[DirectionId], [d1].[Name], [d1].[Type], [d1].[UpdatedAt], [d2].[Id], [d2].[Abbreviation], [d2].[CreatedAt], [d2].[Name], [d2].[Type], [d2].[UpdatedAt]
FROM [Projects] AS [p]
LEFT JOIN [ProjectMasters] AS [p0] ON [p].[ProjectMasterId] = [p0].[Id]
LEFT JOIN [Daos] AS [d0] ON [p].[Id] = [d0].[ProjectId]
LEFT JOIN [Users] AS [u] ON [p].[InitiatorId] = [u].[Id]
LEFT JOIN [Divisions] AS [d1] ON [p].[DivisionId] = [d1].[Id]
LEFT JOIN [Directions] AS [d2] ON [p].[DirectionId] = [d2].[Id]
WHERE [p].[DivisionId] IS NOT NULL AND [p].[DivisionId] IN (
    SELECT [d].[value]
    FROM OPENJSON(@__divisionIds_0) WITH ([value] nvarchar(450) '$') AS [d]
)
ORDER BY [p].[CreatedAt] DESC
