BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'BUDGET_APPROVED'
    WHERE Action LIKE N'Engagement budgétaire approuvé%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'BUDGET_REJECTED'
    WHERE Action LIKE N'Engagement budgétaire rejeté%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'LOT_AWARDED'
    WHERE Action LIKE N'Le marché du lot % a été attribué à %';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'LOT_UNSUCCESSFUL'
    WHERE Action LIKE N'Le lot n°% a été déclaré infructueux%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'PAYMENT_FILE_VALIDATED_SOR'
    WHERE Action LIKE N'Dossier de paiement validé et transmis au TP%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'PAYMENT_VALIDATED_TP'
    WHERE Action LIKE N'Paiement validé et signé%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
        Action = N'SB_COMMENT_ADDED'
    WHERE Action LIKE N'Commentaire SB ajouté%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE ProjectHistories
    SET Details = CASE WHEN Details IS NULL OR Details = N''
                       THEN LTRIM(REPLACE(Action, N'Passage à la contractualisation.', N''))
                       ELSE Details END,
        Action = N'PASS_TO_CONTRACTING'
    WHERE Action LIKE N'Passage à la contractualisation%';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN

    UPDATE h
    SET Action = CASE u.Role WHEN N'SOR' THEN N'PAYMENT_FILE_REJECTED_SOR'
                             WHEN N'TP'  THEN N'PAYMENT_REJECTED_TP'
                             ELSE h.Action END
    FROM ProjectHistories h
    JOIN Users u ON u.Id = h.UserId
    WHERE h.Action LIKE N'Dossier de paiement rejeté%' AND u.Role IN (N'SOR', N'TP');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093609_NormaliseHistoryActions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101093609_NormaliseHistoryActions', N'9.0.7');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093850_UniqueReferences'
)
BEGIN
    DECLARE @var sysname;
    SELECT @var = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Daos]') AND [c].[name] = N'Reference');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Daos] DROP CONSTRAINT [' + @var + '];');
    ALTER TABLE [Daos] ALTER COLUMN [Reference] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093850_UniqueReferences'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Markets]') AND [c].[name] = N'Reference');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Markets] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [Markets] ALTER COLUMN [Reference] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093850_UniqueReferences'
)
BEGIN

    IF EXISTS (SELECT Reference FROM Daos WHERE Reference IS NOT NULL AND Reference <> N'' GROUP BY Reference HAVING COUNT(*) > 1)
        PRINT 'UX_Daos_Reference NOT created: duplicate DAO references exist (see Docs/duplicate-references.sql).';
    ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Daos_Reference')
        EXEC(N'CREATE UNIQUE INDEX UX_Daos_Reference ON Daos(Reference) WHERE Reference IS NOT NULL AND Reference <> N''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093850_UniqueReferences'
)
BEGIN

    IF EXISTS (SELECT Reference FROM Markets WHERE Reference IS NOT NULL AND Reference <> N'' GROUP BY Reference HAVING COUNT(*) > 1)
        PRINT 'UX_Markets_Reference NOT created: duplicate market references exist (see Docs/duplicate-references.sql).';
    ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Markets_Reference')
        EXEC(N'CREATE UNIQUE INDEX UX_Markets_Reference ON Markets(Reference) WHERE Reference IS NOT NULL AND Reference <> N''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101093850_UniqueReferences'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101093850_UniqueReferences', N'9.0.7');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104220530_DossierV2Consultations'
)
BEGIN
    ALTER TABLE [Documents] ADD [FileVersion] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104220530_DossierV2Consultations'
)
BEGIN
    CREATE TABLE [DocumentConsultations] (
        [Id] nvarchar(450) NOT NULL,
        [DocumentId] nvarchar(450) NOT NULL,
        [FileVersion] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [UserName] nvarchar(255) NULL,
        [UserRole] nvarchar(50) NULL,
        [Stage] nvarchar(64) NOT NULL,
        [Method] nvarchar(16) NOT NULL,
        [ConsultedAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DocumentConsultations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DocumentConsultations_Documents_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [Documents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104220530_DossierV2Consultations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DocumentConsultations_Document_Version_User_Stage] ON [DocumentConsultations] ([DocumentId], [FileVersion], [UserId], [Stage]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104220530_DossierV2Consultations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261104220530_DossierV2Consultations', N'9.0.7');
END;

COMMIT;
GO

