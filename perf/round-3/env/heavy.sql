-- Round 3: stress layer on top of the generated perf DB (datagen/generate.sql).
-- The generator's averages (~7 documents and ~23 history rows per DAO, 2.3k notifications for the busiest SM)
-- hide what happens to one large dossier or one long-lived account. This adds, deterministically:
--   * H1 (a VALIDATION_SM DAO with 8 lots, in perf.sm.0017's scope): 400 more documents and 3,000 more history rows
--   * perf.sm.0017: 25,000 more notifications (10 % unread) and a consultation for each of H1's documents
-- Usage: sqlcmd -S .\SQLEXPRESS01 -E -C -d SIGAO_DB_PERF_R3 -i heavy.sql
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE '%PERF%' BEGIN RAISERROR('heavy.sql only runs on a PERF database', 16, 1); RETURN; END;

DECLARE @h1 nvarchar(450) = N'9c7e818b-6532-42da-cf5b-ffd9a87cf1dc';
DECLARE @sm nvarchar(450) = (SELECT Id FROM Users WHERE Email = N'perf.sm.0017@sigao.test');
DECLARE @st nvarchar(450) = (SELECT InitiatorId FROM Projects WHERE Id = @h1);
DECLARE @anchor datetime2 = '2026-11-12T08:00:00';

IF EXISTS (SELECT 1 FROM Documents WHERE Id LIKE N'heavy-doc-%') BEGIN PRINT 'already applied'; RETURN; END;

;WITH n AS (SELECT TOP (25000) i = ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) FROM sys.all_objects a CROSS JOIN sys.all_objects b)
SELECT i INTO #n FROM n;

-- 400 documents: "Autre" pieces (category 7) with a few earlier versions, shared sample files
INSERT Documents (Id, Name, Url, Size, Category, Type, DocumentableId, DocumentableType, Description, UploadedBy, CreatedAt, UpdatedAt, FileVersion)
SELECT CONCAT(N'heavy-doc-', i), CONCAT(N'piece_complementaire_', i, N'.pdf'), N'/uploads/documents/perf/sample-200k.pdf',
       204800, CASE WHEN i % 50 = 0 THEN 2 ELSE 7 END, N'application/pdf', @h1, N'Dao', NULL, @st,
       DATEADD(minute, -i * 7, @anchor), DATEADD(minute, -i * 7, @anchor), 1 + i % 3
FROM #n WHERE i <= 400;

-- 3,000 history rows on H1 (draft saves and returns, the actions a long back-and-forth leaves)
INSERT ProjectHistories (Id, Timestamp, ProjectId, UserId, Action, Stage, ActionDate, Details, EndDate, CreatedAt, UpdatedAt, MarketId)
SELECT CONCAT(N'heavy-hist-', i), DATEADD(second, -i * 97, @anchor), @h1, CASE WHEN i % 2 = 0 THEN @st ELSE @sm END,
       CASE i % 3 WHEN 0 THEN N'DAO_DRAFT_SAVED' WHEN 1 THEN N'DAO_SUBMITTED_SM' ELSE N'DAO_RETURNED_TO_ST' END,
       CASE i % 3 WHEN 1 THEN N'VALIDATION_SM' ELSE N'ELABORATION' END,
       DATEADD(second, -i * 97, @anchor), CONCAT(N'Remarque ', i), NULL,
       DATEADD(second, -i * 97, @anchor), DATEADD(second, -i * 97, @anchor), NULL
FROM #n WHERE i <= 3000;

-- 25,000 notifications for the busiest SM, spread over the dossiers they can see, 10 % unread
SELECT p.Id, rn = ROW_NUMBER() OVER (ORDER BY p.Id) INTO #scope
FROM Projects p JOIN UserProjectAccess a ON a.UserId = @sm AND a.DirectionId = p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId = p.DivisionId);
DECLARE @scopeCount int = (SELECT COUNT(*) FROM #scope);
INSERT Notifications (Id, UserId, ActorId, ProjectId, Message, IsRead, CreatedAt, UpdatedAt)
SELECT CONCAT(N'heavy-notif-', n.i), @sm, @st, s.Id, CONCAT(N'Le DAO a été mis à jour (', n.i, N').'),
       CASE WHEN n.i % 10 = 0 THEN 0 ELSE 1 END, DATEADD(minute, -n.i * 11, @anchor), DATEADD(minute, -n.i * 11, @anchor)
FROM #n n JOIN #scope s ON s.rn = 1 + n.i % @scopeCount;

-- The SM has read every one of H1's documents (the reading gate's input)
INSERT DocumentConsultations (Id, DocumentId, FileVersion, UserId, UserName, UserRole, Stage, Method, ConsultedAt, CreatedAt, UpdatedAt)
SELECT CONCAT(N'heavy-cons-', d.Id), d.Id, d.FileVersion, @sm, N'Perf SM', N'SM', N'VALIDATION_SM', N'PREVIEW', @anchor, @anchor, @anchor
FROM Documents d WHERE d.DocumentableId = @h1;

EXEC sp_updatestats;
SELECT h1_documents = (SELECT COUNT(*) FROM Documents WHERE DocumentableId = @h1),
       h1_history = (SELECT COUNT(*) FROM ProjectHistories WHERE ProjectId = @h1),
       sm_notifications = (SELECT COUNT(*) FROM Notifications WHERE UserId = @sm),
       sm_unread = (SELECT COUNT(*) FROM Notifications WHERE UserId = @sm AND IsRead = 0);
