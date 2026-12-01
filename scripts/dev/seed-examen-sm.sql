-- =====================================================================================================================
-- Four example DAOs at the SM's review step (« Examen SM »), one per situation the SM meets there:
--   1. Première soumission      3 lots, all pieces present, nothing consulted yet, launch in 6 weeks
--   2. Resoumis après retour SM lot unique, the SM's remark treated, the ST's « Réponse aux remarques », CPS replaced
--                               (v2) since the SM read it, two pieces already consulted
--   3. Retour du CE             2 lots, the CE's remarks not yet treated (correction panel), launch in 10 days
--   4. En retard et incomplet   2 lots, waiting 22 days, launch passed 8 days ago, the « Avis » piece is missing
--
-- LOCAL dev data only. Idempotent: the rows of an earlier run (ids starting with « exsm- ») are removed first.
-- The stage is EXAMEN_SM once the migration 20261117120000_ExamenSmStage has run, VALIDATION_SM before (that migration
-- then renames these rows with the others).
--
-- Run (Windows auth, UTF-8 input):
--   sqlcmd -C -E -S .\SQLEXPRESS -d SIGAO_DB_RUN -f 65001 -b -i scripts/dev/seed-examen-sm.sql
-- Titles start with « Exemple examen SM » (/daos?q=Exemple examen SM).
-- =====================================================================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON; -- filtered indexes (sqlcmd turns it off by default)
BEGIN TRAN;

DECLARE @sm nvarchar(50) = CASE WHEN EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = N'20261117120000_ExamenSmStage')
                                THEN N'EXAMEN_SM' ELSE N'VALIDATION_SM' END;
DECLARE @today datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
DECLARE @pdfSha nvarchar(64) = N'8DC6CD5322560D934EA4CE9009E341D029BF605204E0128BECACE6B5CD382C4B';

-- ---- clean an earlier run ------------------------------------------------------------------------------------------
DELETE FROM DocumentConsultations WHERE DocumentId LIKE N'exsm-%';
DELETE FROM DocumentVersions      WHERE DocumentId LIKE N'exsm-%';
DELETE FROM Documents             WHERE Id LIKE N'exsm-%';
DELETE FROM Revisions             WHERE Id LIKE N'exsm-%';
DELETE FROM StageTransitions      WHERE ProjectId LIKE N'exsm-%';
DELETE FROM ProjectHistories      WHERE ProjectId LIKE N'exsm-%';
DELETE FROM Notifications         WHERE ProjectId LIKE N'exsm-%';
DELETE FROM Lots                  WHERE DaoId LIKE N'exsm-%';
DELETE FROM Daos                  WHERE Id LIKE N'exsm-%';
DELETE FROM Projects              WHERE Id LIKE N'exsm-%';
DELETE FROM ProjectMasters        WHERE Id LIKE N'exsm-%';

-- ---- the four dossiers -------------------------------------------------------------------------------------------
-- n, division, direction, title, nature, priority, created (days ago), launch (days from today)
DECLARE @p TABLE (n int, division nvarchar(50), direction nvarchar(50), title nvarchar(300), nature nvarchar(50),
                  priority nvarchar(50), createdAgo int, launchIn int, description nvarchar(500));
INSERT @p VALUES
 (1, N'div-daplc', N'dir-daf', N'Exemple examen SM : première soumission — réhabilitation de trois sites régionaux', N'Travaux', N'Moyenne', 6, 42,
     N'Première soumission au Service des marchés : trois lots, toutes les pièces sont jointes, aucune n’a encore été consultée.'),
 (2, N'div-dsi',   N'dir-sg',  N'Exemple examen SM : resoumis après retour — licences et support logiciel', N'Services', N'Moyenne', 20, 20,
     N'Retourné par le SM pour corrections puis soumis à nouveau avec une réponse aux remarques ; le CPS a été remplacé.'),
 (3, N'div-dl',    N'dir-dler', N'Exemple examen SM : retour du CE — équipements de laboratoire', N'Fournitures', N'Élevée', 25, 10,
     N'Transmis au CE, qui a demandé des révisions : le dossier est revenu au SM, remarques non encore traitées.'),
 (4, N'div-dcc',   N'dir-dg',  N'Exemple examen SM : en retard et incomplet — gardiennage des sites', N'Services', N'Élevée', 30, -8,
     N'En attente du SM depuis 22 jours, lancement prévu dépassé de 8 jours, l’avis d’appel d’offres n’est pas joint.');

INSERT ProjectMasters (Id, Identifier, Title, Description, DivisionId, Priority, ExpectedLaunchDate, Nature, PassationMode, IsPpm, CreatedAt, UpdatedAt)
SELECT CONCAT(N'exsm-pm-', n), CONCAT(N'EXSM-PPM-0', n), SUBSTRING(title, CHARINDEX(N'— ', title) + 2, 300), CONCAT(N'Programme prévisionnel : ', description),
       division, priority, DATEADD(day, launchIn, @today), nature, N'AO', 1, DATEADD(day, -createdAgo - 30, @today), DATEADD(day, -createdAgo - 30, @today)
FROM @p;

INSERT Projects (Id, ProjectMasterId, InitiatorId, DirectionId, DivisionId, CreatedAt, UpdatedAt)
SELECT CONCAT(N'exsm-project-', n), CONCAT(N'exsm-pm-', n), N'user-st', direction, division,
       DATEADD(hour, 8, DATEADD(day, -createdAgo, @today)), SYSUTCDATETIME()
FROM @p;

INSERT Daos (Id, Title, Description, Stage, ExpectedLaunchDate, Reference, IsPublished, CommissionTransmission, DaoSigned, ProjectId, CreatedAt, UpdatedAt, Nature, PassationMode, Priority)
SELECT CONCAT(N'exsm-dao-', n), title, description, @sm, DATEADD(day, launchIn, @today), NULL, NULL, NULL, NULL, CONCAT(N'exsm-project-', n),
       DATEADD(hour, 8, DATEADD(day, -createdAgo, @today)), SYSUTCDATETIME(), nature, N'AO', priority
FROM @p;

-- ---- lots --------------------------------------------------------------------------------------------------------
INSERT Lots (Id, DaoId, LotNumber, Title, Description, EstimatedBudget, AwardedBidId, MarketId, CreatedAt, UpdatedAt)
SELECT CONCAT(N'exsm-lot-', d, N'-', l), CONCAT(N'exsm-dao-', d), CAST(l AS nvarchar(10)), t, N'', b, NULL, NULL, SYSUTCDATETIME(), SYSUTCDATETIME()
FROM (VALUES
 (1, 1, N'Site de Meknès — gros œuvre et étanchéité', 1850000),
 (1, 2, N'Site de Fès — menuiserie et peinture', 920000),
 (1, 3, N'Site d’Ifrane — électricité et plomberie', 640000),
 (2, 1, N'Licences, mises à jour et support annuel', 1200000),
 (3, 1, N'Chromatographes et accessoires', 2400000),
 (3, 2, N'Consommables de laboratoire', 380000),
 (4, 1, N'Gardiennage du siège', 780000),
 (4, 2, N'Gardiennage des antennes régionales', 1150000)
) v(d, l, t, b);

-- ---- history (and the stage transitions the follow-up measures from) ---------------------------------------------
-- dossier, seq, user, role, action, stage ('SM' = the SM review stage), days ago, hour, details
DECLARE @h TABLE (d int, s int, userId nvarchar(50), role nvarchar(10), action nvarchar(100), stage nvarchar(50), ago int, hr int, details nvarchar(1000));
INSERT @h VALUES
 (1, 1, N'user-st', N'ST', N'DAO_CREATED',        N'ELABORATION', 6, 9,  N''),
 (1, 2, N'user-st', N'ST', N'DAO_DRAFT_SAVED',    N'ELABORATION', 3, 15, N''),
 (1, 3, N'user-st', N'ST', N'DAO_SUBMITTED_SM',   N'SM',          1, 10, N''),

 (2, 1, N'user-st', N'ST', N'DAO_CREATED',        N'ELABORATION', 20, 9,  N''),
 (2, 2, N'user-st', N'ST', N'DAO_SUBMITTED_SM',   N'SM',          14, 11, N''),
 (2, 3, N'user-sm', N'SM', N'DAO_RETURNED_TO_ST', N'ELABORATION', 9,  16, N'Le CPS doit préciser les niveaux de service (délai d’intervention) et les pénalités associées.'),
 (2, 4, N'user-st', N'ST', N'DAO_SUBMITTED_SM',   N'SM',          2,  10, N'Réponse aux remarques : CPS remplacé (v2) — article 12 ajouté : intervention sous 4 h ouvrées, pénalité de 0,5 ‰ par heure de retard.'),

 (3, 1, N'user-st', N'ST', N'DAO_CREATED',            N'ELABORATION',   25, 9,  N''),
 (3, 2, N'user-st', N'ST', N'DAO_SUBMITTED_SM',       N'SM',            15, 10, N''),
 (3, 3, N'user-sm', N'SM', N'DAO_SENT_TO_CE',         N'VALIDATION_CE', 10, 14, N''),
 (3, 4, N'user-ce', N'CE', N'DAO_REVISION_REQUEST_CE', N'SM',           3,  11, N'Le RC doit fixer la caution provisoire par lot ; l’estimation du lot 2 n’est pas justifiée.'),

 (4, 1, N'user-st', N'ST', N'DAO_CREATED',        N'ELABORATION', 30, 9,  N''),
 (4, 2, N'user-st', N'ST', N'DAO_SUBMITTED_SM',   N'SM',          22, 10, N'');

INSERT ProjectHistories (Id, [Timestamp], ProjectId, UserId, Action, Stage, ActionDate, Details, EndDate, CreatedAt, UpdatedAt, MarketId, ActorRole)
SELECT CONCAT(N'exsm-hist-', d, N'-', s), DATEADD(hour, hr, DATEADD(day, -ago, @today)), CONCAT(N'exsm-project-', d), userId, action,
       CASE stage WHEN N'SM' THEN @sm ELSE stage END, DATEADD(day, -ago, @today), details, NULL,
       DATEADD(hour, hr, DATEADD(day, -ago, @today)), DATEADD(hour, hr, DATEADD(day, -ago, @today)), NULL, role
FROM @h;

-- each entry moves the dossier from the stage of the entry before it (creation: from nothing)
INSERT StageTransitions (Id, ProjectId, FromStage, ToStage, [At], RecordedAt, ActorId, ActorRole, Kind, Remark, HistoryEntryId, Reconstructed, CreatedAt, UpdatedAt)
SELECT CONCAT(N'exsm-tr-', h.d, N'-', h.s), CONCAT(N'exsm-project-', h.d),
       CASE prev.stage WHEN N'SM' THEN @sm ELSE prev.stage END,
       CASE h.stage WHEN N'SM' THEN @sm ELSE h.stage END,
       DATEADD(day, -h.ago, @today), DATEADD(hour, h.hr, DATEADD(day, -h.ago, @today)), h.userId, h.role,
       CASE WHEN prev.s IS NULL THEN N'creation'
            WHEN h.action IN (N'DAO_RETURNED_TO_ST', N'DAO_REVISION_REQUEST_CE') THEN N'return' ELSE N'forward' END,
       NULLIF(CASE WHEN h.action IN (N'DAO_RETURNED_TO_ST', N'DAO_REVISION_REQUEST_CE') THEN h.details END, N''),
       CONCAT(N'exsm-hist-', h.d, N'-', h.s), 0, SYSUTCDATETIME(), SYSUTCDATETIME()
FROM @h h
OUTER APPLY (SELECT TOP 1 p.s, p.stage FROM @h p WHERE p.d = h.d AND p.s < h.s ORDER BY p.s DESC) prev
WHERE prev.s IS NULL OR prev.stage <> h.stage;

-- ---- remarks (2: the SM's, treated by the resubmission; 3: the CE's, still open) -----------------------------------
INSERT Revisions (Id, UserId, [From], Comment, [Date], Treated, CreatedAt, UpdatedAt, ReviewableId, ReviewableType)
SELECT CONCAT(N'exsm-rev-', h.d), h.userId, h.role, h.details, DATEADD(hour, h.hr, DATEADD(day, -h.ago, @today)),
       CASE h.d WHEN 2 THEN 1 ELSE 0 END, DATEADD(hour, h.hr, DATEADD(day, -h.ago, @today)), SYSUTCDATETIME(), CONCAT(N'exsm-dao-', h.d), N'Dao'
FROM @h h WHERE h.action IN (N'DAO_RETURNED_TO_ST', N'DAO_REVISION_REQUEST_CE');

-- ---- documents (category: 0 CPS, 1 RC, 2 note de présentation, 3 avis, 7 autre) -----------------------------------
DECLARE @doc TABLE (d int, k nvarchar(20), cat int, name nvarchar(200), ver int, ago int);
INSERT @doc VALUES
 (1, N'cps', 0, N'cps.pdf', 1, 3), (1, N'rc', 1, N'rc.pdf', 1, 3), (1, N'note', 2, N'note_de_presentation.pdf', 1, 3),
 (1, N'avis', 3, N'avis.pdf', 1, 3), (1, N'plans', 7, N'plans_des_sites.pdf', 1, 2),
 (2, N'cps', 0, N'cps.pdf', 2, 2), (2, N'rc', 1, N'rc.pdf', 1, 15), (2, N'note', 2, N'note_de_presentation.pdf', 1, 15),
 (2, N'avis', 3, N'avis.pdf', 1, 15),
 (3, N'cps', 0, N'cps.pdf', 1, 16), (3, N'rc', 1, N'rc.pdf', 1, 16), (3, N'note', 2, N'note_de_presentation.pdf', 1, 16),
 (3, N'avis', 3, N'avis.pdf', 1, 16), (3, N'estim', 7, N'detail_estimatif_lot_2.pdf', 1, 16),
 (4, N'cps', 0, N'cps.pdf', 1, 23), (4, N'rc', 1, N'rc.pdf', 1, 23), (4, N'note', 2, N'note_de_presentation.pdf', 1, 23);

INSERT Documents (Id, Name, Url, Size, Category, Type, DocumentableId, DocumentableType, Description, UploadedBy, CreatedAt, UpdatedAt, FileVersion, WithdrawalReason, WithdrawnAt, WithdrawnBy)
SELECT CONCAT(N'exsm-doc-', d, N'-', k), name, N'/uploads/documents/seed/sample.pdf', 606, cat, N'application/pdf',
       CONCAT(N'exsm-project-', d), N'Dao', NULL, N'user-st', DATEADD(hour, 9, DATEADD(day, -ago, @today)), DATEADD(hour, 9, DATEADD(day, -ago, @today)), ver, NULL, NULL, NULL
FROM @doc;

-- one version row per version (2's CPS: v1 when first submitted, v2 with the resubmission)
INSERT DocumentVersions (Id, DocumentId, Number, StoragePath, FileName, Size, ContentType, Sha256, UploadedBy, Backfilled, CreatedAt, UpdatedAt)
SELECT CONCAT(N'exsm-ver-', x.d, N'-', x.k, N'-', v.n), CONCAT(N'exsm-doc-', x.d, N'-', x.k), v.n, N'/uploads/documents/seed/sample.pdf', x.name, 606,
       N'application/pdf', @pdfSha, N'user-st', 0, t.at, t.at
FROM @doc x
CROSS APPLY (VALUES (1), (2)) v(n)
CROSS APPLY (SELECT DATEADD(hour, 9, DATEADD(day, CASE WHEN v.n = 1 AND x.ver = 2 THEN -15 ELSE -x.ago END, @today)) at) t
WHERE v.n <= x.ver;

-- ---- what the SM has already read --------------------------------------------------------------------------------
-- 2: the CPS (v1, replaced since) and the RC during the first review; 3: every piece before transmitting to the CE
INSERT DocumentConsultations (Id, DocumentId, FileVersion, UserId, UserName, UserRole, Stage, Method, ConsultedAt, CreatedAt, UpdatedAt)
SELECT CONCAT(N'exsm-cons-', c.d, N'-', c.k), CONCAT(N'exsm-doc-', c.d, N'-', c.k), 1, N'user-sm', N'Dev SM', N'SM', @sm, N'preview', t.at, t.at, t.at
FROM (VALUES (2, N'cps', 12), (2, N'rc', 12),
             (3, N'cps', 11), (3, N'rc', 11), (3, N'note', 11), (3, N'avis', 11), (3, N'estim', 11)) c(d, k, ago)
CROSS APPLY (SELECT DATEADD(hour, 10, DATEADD(day, -c.ago, @today)) at) t;

COMMIT;

SELECT p.Id AS ProjectId, d.Stage, d.ExpectedLaunchDate, d.Title FROM Projects p JOIN Daos d ON d.ProjectId = p.Id WHERE p.Id LIKE N'exsm-%' ORDER BY p.Id;
