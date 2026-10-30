-- Synthetic production-scale data for SIGAO perf testing.
--
-- Deterministic: the same Seed/Projects/Users/YearsBack/AnchorDate always yields the same rows
-- (ids and random draws are hashes of the seed + row key). Additive: existing rows are kept.
-- Refuses to run unless the current database name contains "PERF".
--
-- Run through run.sh, which supplies every variable:
--   sqlcmd -S .\SQLEXPRESS01 -E -C -b -d SIGAO_DB_PERF -i generate.sql
--          -v Seed=1 Projects=5000 Users=400 YearsBack=3 AnchorDate=2026-10-30 DocUrlPrefix=uploads/documents/perf
--
-- Shapes mirror the dev data: one DAO per project, DAO stage runs ELABORATION..CONTRACTING, later
-- stages live on Markets (one market per awarded lot), Dao documents are keyed by ProjectId,
-- Dao revisions by DaoId, history Action strings are the ones the frontend writes.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT LIKE N'%PERF%'
    THROW 50001, 'generate.sql only runs against a database whose name contains PERF', 1;

DECLARE @seed      int          = $(Seed);
DECLARE @nProjects int          = $(Projects);
DECLARE @nUsers    int          = $(Users);
DECLARE @years     int          = $(YearsBack);
DECLARE @anchor    datetime2(7) = '$(AnchorDate)';
DECLARE @docPrefix nvarchar(200) = N'$(DocUrlPrefix)';
DECLARE @spanDays  int          = @years * 365;
DECLARE @t0 datetime2 = SYSUTCDATETIME();

-- Not re-runnable on the same clone (ids would collide): start from a fresh clone instead.
IF EXISTS (SELECT 1 FROM Users WHERE Email LIKE N'perf.%@sigao.test')
    THROW 50002, 'Generated rows already present: re-clone the database (clone-db.sql) before re-running', 1;

---------------------------------------------------------------------------------------------------
-- Helpers
---------------------------------------------------------------------------------------------------
DROP TABLE IF EXISTS #n;
SELECT TOP (200000) n = CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS int)
INTO #n FROM sys.all_objects a CROSS JOIN sys.all_objects b;
CREATE UNIQUE CLUSTERED INDEX ix_n ON #n(n);

-- Word lists (index-addressed so picks are deterministic)
DROP TABLE IF EXISTS #w;
CREATE TABLE #w (list varchar(10) NOT NULL, i int NOT NULL, v nvarchar(120) NOT NULL, PRIMARY KEY (list, i));
INSERT #w (list, i, v) VALUES
 ('verb',1,N'Acquisition de'),('verb',2,N'Fourniture de'),('verb',3,N'Maintenance des'),('verb',4,N'Travaux de réhabilitation des'),
 ('verb',5,N'Prestations de nettoyage des'),('verb',6,N'Achat de'),('verb',7,N'Location de'),('verb',8,N'Étude et suivi des'),
 ('obj',1,N'matériels informatiques'),('obj',2,N'réactifs de laboratoire'),('obj',3,N'vaccins vétérinaires'),('obj',4,N'véhicules de service'),
 ('obj',5,N'locaux administratifs'),('obj',6,N'équipements de contrôle sanitaire'),('obj',7,N'licences logicielles'),('obj',8,N'produits phytosanitaires'),
 ('obj',9,N'fournitures de bureau'),('obj',10,N'postes frontaliers'),('obj',11,N'chambres froides'),('obj',12,N'kits de diagnostic'),
 ('place',1,N'Rabat'),('place',2,N'Casablanca'),('place',3,N'Fès'),('place',4,N'Marrakech'),('place',5,N'Agadir'),('place',6,N'Tanger'),
 ('place',7,N'Oujda'),('place',8,N'Laâyoune'),('place',9,N'Meknès'),('place',10,N'Béni Mellal'),
 ('first',1,N'Youssef'),('first',2,N'Fatima'),('first',3,N'Mohamed'),('first',4,N'Khadija'),('first',5,N'Omar'),('first',6,N'Salma'),
 ('first',7,N'Hamza'),('first',8,N'Nadia'),('first',9,N'Karim'),('first',10,N'Imane'),('first',11,N'Rachid'),('first',12,N'Leila'),
 ('last',1,N'Alaoui'),('last',2,N'Bennani'),('last',3,N'El Idrissi'),('last',4,N'Tazi'),('last',5,N'Berrada'),('last',6,N'Chraibi'),
 ('last',7,N'Fassi'),('last',8,N'Amrani'),('last',9,N'Ouazzani'),('last',10,N'Lahlou'),
 ('co',1,N'Atlas Équipements'),('co',2,N'Maghreb Services'),('co',3,N'Sahara Technologies'),('co',4,N'Rif Construction'),
 ('co',5,N'Souss Distribution'),('co',6,N'Nord Lab'),('co',7,N'Oriental Fournitures'),('co',8,N'Bouregreg Ingénierie'),
 ('rev',1,N'Merci de compléter le CPS.'),('rev',2,N'Estimation à revoir.'),('rev',3,N'Pièces manquantes dans le dossier.'),
 ('rev',4,N'Corriger la référence du lot.'),('rev',5,N'Préciser les délais d''exécution.');

DECLARE @nVerb int = 8, @nObj int = 12, @nPlace int = 10, @nFirst int = 12, @nLast int = 10, @nCo int = 8, @nRev int = 5;

-- Divisions that belong to a direction (hot ones first: picks are skewed towards low rn)
DROP TABLE IF EXISTS #div;
SELECT rn = CAST(ROW_NUMBER() OVER (ORDER BY d.Id) AS int), DivisionId = d.Id, DirectionId = d.DirectionId,
       DivAbbr = d.Abbreviation, DirAbbr = r.Abbreviation
INTO #div FROM Divisions d JOIN Directions r ON r.Id = d.DirectionId;
DECLARE @nDiv int = (SELECT COUNT(*) FROM #div);
IF @nDiv = 0 THROW 50003, 'No divisions with a direction: seed Directions/Divisions first', 1;

DECLARE @pwdHash nvarchar(max) = (SELECT TOP 1 PasswordHash FROM Users WHERE Role = N'Admin' ORDER BY CreatedAt);

---------------------------------------------------------------------------------------------------
-- Users (+ one UserProjectAccess row each)
---------------------------------------------------------------------------------------------------
DROP TABLE IF EXISTS #role;
CREATE TABLE #role (Role nvarchar(20) PRIMARY KEY, share decimal(4,2), hasDivision bit);
INSERT #role VALUES (N'ST',.50,1),(N'SM',.10,0),(N'CE',.10,0),(N'SB',.08,0),(N'SOR',.10,0),(N'TP',.08,0),(N'Consultant',.04,0);

DROP TABLE IF EXISTS #u;
SELECT UserId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|user|',ro.Role,'|',n.n)) AS uniqueidentifier))),
       ro.Role, k = n.n,
       FullName = CONCAT(f.v, N' ', l.v),
       Email = LOWER(CONCAT(N'perf.', ro.Role, N'.', RIGHT(CONCAT('0000', n.n), 4), N'@sigao.test')),
       dv.DirectionId,
       DivisionId = CASE WHEN ro.hasDivision = 1 OR r.r3 < .5 THEN dv.DivisionId END
INTO #u
FROM #role ro
JOIN #n n ON n.n <= CEILING(@nUsers * ro.share)
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|u|',ro.Role,'|',n.n))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0,
                    r3 = CAST(SUBSTRING(hh.h,5,2) AS int)/65536.0, r4 = CAST(SUBSTRING(hh.h,7,2) AS int)/65536.0) r
JOIN #div dv ON dv.rn = 1 + CAST(FLOOR(POWER(r.r1, 2) * @nDiv) AS int)          -- skewed: a few busy divisions
JOIN #w f ON f.list = 'first' AND f.i = 1 + CAST(FLOOR(r.r2 * @nFirst) AS int)
JOIN #w l ON l.list = 'last'  AND l.i = 1 + CAST(FLOOR(r.r4 * @nLast) AS int);
CREATE UNIQUE CLUSTERED INDEX ix_u ON #u(UserId);

INSERT Users (Id, FullName, Email, PasswordHash, Role, IsActive, DirectionId, DivisionId, LastLoginAt,
              FailedLoginAttempts, LockedUntil, PasswordLastChangedAt, ForcePasswordChange,
              PasswordResetToken, PasswordResetTokenExpiry, CreatedAt, UpdatedAt)
SELECT UserId, FullName, Email, @pwdHash, Role, 1, DirectionId, DivisionId, NULL,
       0, NULL, SYSUTCDATETIME(), 0,      -- password freshly "changed" so the 30-day expiry never kicks in during a run
       -- one second apart: users are listed by UpdatedAt, so equal stamps would make that order plan-dependent
       NULL, NULL, DATEADD(second, -CAST(ROW_NUMBER() OVER (ORDER BY UserId) AS int), DATEADD(day, -@spanDays, @anchor)),
       DATEADD(second, -CAST(ROW_NUMBER() OVER (ORDER BY UserId) AS int), DATEADD(day, -@spanDays, @anchor))
FROM #u;

INSERT UserProjectAccess (Id, UserId, DirectionId, DivisionId, CreatedAt, UpdatedAt)
SELECT LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|upa|',UserId)) AS uniqueidentifier))),
       UserId, DirectionId, DivisionId, DATEADD(day, -@spanDays, @anchor), DATEADD(day, -@spanDays, @anchor)
FROM #u;   -- every role, ST included: project visibility is scoped through these rows

-- Per-role pick tables: same-direction users first, any user of the role as fallback
DROP TABLE IF EXISTS #pickDir; DROP TABLE IF EXISTS #pickAny;
SELECT Role, DirectionId, UserId, rn = CAST(ROW_NUMBER() OVER (PARTITION BY Role, DirectionId ORDER BY UserId) AS int),
       cnt = CAST(COUNT(*) OVER (PARTITION BY Role, DirectionId) AS int)
INTO #pickDir FROM #u;
SELECT Role, UserId, rn = CAST(ROW_NUMBER() OVER (PARTITION BY Role ORDER BY UserId) AS int),
       cnt = CAST(COUNT(*) OVER (PARTITION BY Role) AS int)
INTO #pickAny FROM #u;
CREATE CLUSTERED INDEX ix_pd ON #pickDir(Role, DirectionId, rn);
CREATE CLUSTERED INDEX ix_pa ON #pickAny(Role, rn);

---------------------------------------------------------------------------------------------------
-- ProjectMasters
---------------------------------------------------------------------------------------------------
DECLARE @nMasters int = CEILING(@nProjects * 0.7);
DECLARE @nST int = (SELECT COUNT(*) FROM #u WHERE Role = N'ST');

DROP TABLE IF EXISTS #m;
SELECT MasterId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|master|',n.n)) AS uniqueidentifier))),
       k = n.n, OwnerId = st.UserId, u.DirectionId, u.DivisionId, dv.DirAbbr, dv.DivAbbr,
       Title = CONCAT(vb.v, N' ', ob.v, N' - ', pl.v),
       Priority = CASE WHEN r.r3 < .25 THEN N'Élevée' WHEN r.r3 < .80 THEN N'Moyenne' ELSE N'Faible' END,
       Nature   = CASE WHEN r.r4 < .40 THEN N'Fournitures' WHEN r.r4 < .80 THEN N'Services' ELSE N'Travaux' END,
       PassationMode = CASE WHEN r.r5 < .85 THEN N'AO' ELSE N'BC' END,
       IsPpm = CAST(CASE WHEN r.r6 < .8 THEN 1 ELSE 0 END AS bit),
       -- age skewed towards recent: volume grows over time
       CreatedAt = DATEADD(minute, -CAST((1 - SQRT(r.r7)) * @spanDays * 1440 AS int), @anchor)
INTO #m
FROM #n n
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|m|',n.n))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0,
                    r3 = CAST(SUBSTRING(hh.h,5,2) AS int)/65536.0, r4 = CAST(SUBSTRING(hh.h,7,2) AS int)/65536.0,
                    r5 = CAST(SUBSTRING(hh.h,9,2) AS int)/65536.0, r6 = CAST(SUBSTRING(hh.h,11,2) AS int)/65536.0,
                    r7 = CAST(SUBSTRING(hh.h,13,2) AS int)/65536.0, r8 = CAST(SUBSTRING(hh.h,15,2) AS int)/65536.0,
                    r9 = CAST(SUBSTRING(hh.h,17,2) AS int)/65536.0) r
JOIN #pickAny st ON st.Role = N'ST' AND st.rn = 1 + CAST(FLOOR(r.r1 * @nST) AS int)
JOIN #u u ON u.UserId = st.UserId
JOIN #div dv ON dv.DivisionId = u.DivisionId
JOIN #w vb ON vb.list = 'verb'  AND vb.i = 1 + CAST(FLOOR(r.r2 * @nVerb) AS int)
JOIN #w ob ON ob.list = 'obj'   AND ob.i = 1 + CAST(FLOOR(r.r8 * @nObj) AS int)
JOIN #w pl ON pl.list = 'place' AND pl.i = 1 + CAST(FLOOR(r.r9 * @nPlace) AS int)
WHERE n.n <= @nMasters;
CREATE UNIQUE CLUSTERED INDEX ix_m ON #m(k);

-- Unique CreatedAt (see the same step for history below): lists are ordered by CreatedAt alone, so ties
-- would make response order depend on the query plan and break the equivalence harness.
WITH t AS (SELECT CreatedAt, rn = ROW_NUMBER() OVER (PARTITION BY CreatedAt ORDER BY k) FROM #m)
UPDATE t SET CreatedAt = DATEADD(millisecond, -(rn - 1), CreatedAt) WHERE rn > 1;

INSERT ProjectMasters (Id, Identifier, Title, Description, DivisionId, Priority, ExpectedLaunchDate, Nature, PassationMode, IsPpm, CreatedAt, UpdatedAt)
SELECT MasterId, CONCAT(DirAbbr, N'-', DivAbbr, N'-', RIGHT(CONCAT('000000', k), 6)), Title,
       CONCAT(N'Projet cadre : ', Title, N'. Programme prévisionnel des marchés de la division ', DivAbbr, N'.'),
       DivisionId, Priority, DATEFROMPARTS(YEAR(DATEADD(month, 3, CreatedAt)), MONTH(DATEADD(month, 3, CreatedAt)), 1),
       Nature, PassationMode, IsPpm, CreatedAt, CreatedAt
FROM #m;

---------------------------------------------------------------------------------------------------
-- Projects + Daos
---------------------------------------------------------------------------------------------------
-- Stage index (DAO): 0 ELABORATION .. 7 CONTRACTING. Older projects are further along; ~200 days to contracting.
DROP TABLE IF EXISTS #p;
SELECT ProjectId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|project|',n.n)) AS uniqueidentifier))),
       DaoId     = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|dao|',n.n)) AS uniqueidentifier))),
       k = n.n, m.MasterId, InitiatorId = m.OwnerId, m.DirectionId, m.DivisionId,
       Title = CASE WHEN r.r6 < .3 THEN CONCAT(N'AO - ', m.Title) ELSE m.Title END,
       m.Nature, m.PassationMode, m.Priority, c.CreatedAt,
       AgeDays = DATEDIFF(day, c.CreatedAt, @anchor),
       StageIdx = CASE WHEN p.prog >= 1 THEN 7 ELSE CAST(FLOOR(p.prog * 7) AS int) END,
       NLots = CASE WHEN r.r4 < .55 THEN 1 WHEN r.r4 < .85 THEN 2 + CAST(FLOOR(r.r5 * 2) AS int) ELSE 4 + CAST(FLOOR(r.r5 * 5) AS int) END,
       r7 = r.r7, r8 = r.r8
INTO #p
FROM #n n
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|p|',n.n))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0,
                    r3 = CAST(SUBSTRING(hh.h,5,2) AS int)/65536.0, r4 = CAST(SUBSTRING(hh.h,7,2) AS int)/65536.0,
                    r5 = CAST(SUBSTRING(hh.h,9,2) AS int)/65536.0, r6 = CAST(SUBSTRING(hh.h,11,2) AS int)/65536.0,
                    r7 = CAST(SUBSTRING(hh.h,13,2) AS int)/65536.0, r8 = CAST(SUBSTRING(hh.h,15,2) AS int)/65536.0) r
JOIN #m m ON m.k = 1 + CAST(FLOOR(r.r1 * @nMasters) AS int)
CROSS APPLY (SELECT CreatedAt = CASE WHEN DATEADD(minute, CAST(r.r2 * 60 * 1440 AS int), m.CreatedAt) > @anchor
                                     THEN @anchor ELSE DATEADD(minute, CAST(r.r2 * 60 * 1440 AS int), m.CreatedAt) END) c
CROSS APPLY (SELECT prog = DATEDIFF(day, c.CreatedAt, @anchor) / 200.0 * (0.4 + 1.2 * r.r3)) p
WHERE n.n <= @nProjects;
CREATE UNIQUE CLUSTERED INDEX ix_p ON #p(k);
CREATE UNIQUE INDEX ix_p_id ON #p(ProjectId);

-- Unique CreatedAt: ~270 projects are capped at @anchor, and "newest first" among them would depend on the plan
WITH t AS (SELECT CreatedAt, rn = ROW_NUMBER() OVER (PARTITION BY CreatedAt ORDER BY k) FROM #p)
UPDATE t SET CreatedAt = DATEADD(millisecond, -(rn - 1), CreatedAt) WHERE rn > 1;

INSERT Projects (Id, ProjectMasterId, InitiatorId, DirectionId, DivisionId, CreatedAt, UpdatedAt)
SELECT ProjectId, MasterId, InitiatorId, DirectionId, DivisionId, CreatedAt, CreatedAt FROM #p;

DROP TABLE IF EXISTS #stage;
CREATE TABLE #stage (Idx int PRIMARY KEY, Stage nvarchar(40) NOT NULL);
INSERT #stage VALUES (0,N'ELABORATION'),(1,N'VALIDATION_SM'),(2,N'VALIDATION_CE'),(3,N'VALIDATION_ESTIMATION_SB'),
                     (4,N'READY_FOR_PUBLICATION'),(5,N'TENDERING'),(6,N'AWARDING'),(7,N'CONTRACTING');

INSERT Daos (Id, Title, Description, Stage, ExpectedLaunchDate, Reference, IsPublished, CommissionTransmission, DaoSigned,
             ProjectId, CreatedAt, UpdatedAt, Nature, PassationMode, Priority)
SELECT p.DaoId, p.Title,
       CONCAT(N'Dossier d''appel d''offres relatif à : ', p.Title, N'. Le présent dossier définit les conditions de passation et d''exécution.'),
       s.Stage,
       DATEFROMPARTS(YEAR(DATEADD(month, 2, p.CreatedAt)), MONTH(DATEADD(month, 2, p.CreatedAt)), 1),
       CASE WHEN p.StageIdx >= 2 THEN CONCAT(RIGHT(CONCAT('0', 1 + p.k % 99), 2), N'/', YEAR(p.CreatedAt)) END,
       CASE WHEN p.StageIdx >= 5 THEN 1 WHEN p.StageIdx >= 2 THEN 0 END,
       CASE WHEN p.StageIdx >= 5 THEN 1 WHEN p.StageIdx >= 2 THEN 0 END,
       CASE WHEN p.StageIdx >= 5 THEN 1 WHEN p.StageIdx = 4 THEN CASE WHEN p.r7 < .5 THEN 1 ELSE 0 END END,
       p.ProjectId, p.CreatedAt, DATEADD(day, p.AgeDays * 0.8, p.CreatedAt),
       p.Nature, p.PassationMode, p.Priority
FROM #p p JOIN #stage s ON s.Idx = p.StageIdx;

-- One reviewer of each role per project, preferring the project's direction
DROP TABLE IF EXISTS #pr;
SELECT p.ProjectId, ro.Role,
       UserId = COALESCE(pd.UserId, pa.UserId)
INTO #pr
FROM #p p
CROSS JOIN (VALUES (N'SM'),(N'CE'),(N'SB'),(N'SOR'),(N'TP')) ro(Role)
CROSS APPLY (SELECT x = CAST(CAST(SUBSTRING(HASHBYTES('SHA2_256', CONCAT(@seed,'|pr|',p.k,'|',ro.Role)),1,4) AS int) & 0x7fffffff AS bigint)) hh
OUTER APPLY (SELECT TOP 1 d.UserId FROM #pickDir d WHERE d.Role = ro.Role AND d.DirectionId = p.DirectionId AND d.rn = 1 + hh.x % d.cnt) pd
OUTER APPLY (SELECT TOP 1 a.UserId FROM #pickAny a WHERE a.Role = ro.Role AND a.rn = 1 + hh.x % a.cnt) pa;
INSERT #pr (ProjectId, Role, UserId) SELECT ProjectId, N'ST', InitiatorId FROM #p;
CREATE UNIQUE CLUSTERED INDEX ix_pr ON #pr(ProjectId, Role);

---------------------------------------------------------------------------------------------------
-- Lots, Bids, awards, Markets, MarketContracts
---------------------------------------------------------------------------------------------------
DROP TABLE IF EXISTS #l;
SELECT LotId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|lot|',p.k,'|',n.n)) AS uniqueidentifier))),
       p.k, LotNo = n.n, p.DaoId, p.ProjectId, p.StageIdx, p.CreatedAt, p.AgeDays,
       Budget = CAST(ROUND(POWER(10.0, 4.7 + 2.7 * r.r1), -3) AS decimal(18,2)),
       NBids = 2 + CAST(FLOOR(r.r2 * 7) AS int),
       MarketProg = (p.AgeDays - 200) / 365.0 * (0.5 + r.r3),
       MarketStep = CAST(FLOOR(r.r4 * 8) AS int),
       ob.v AS Item
INTO #l
FROM #p p
JOIN #n n ON n.n <= p.NLots
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|l|',p.k,'|',n.n))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0,
                    r3 = CAST(SUBSTRING(hh.h,5,2) AS int)/65536.0, r4 = CAST(SUBSTRING(hh.h,7,2) AS int)/65536.0,
                    r5 = CAST(SUBSTRING(hh.h,9,2) AS int)/65536.0) r
JOIN #w ob ON ob.list = 'obj' AND ob.i = 1 + CAST(FLOOR(r.r5 * @nObj) AS int);
CREATE UNIQUE CLUSTERED INDEX ix_l ON #l(LotId);

DROP TABLE IF EXISTS #b;
SELECT BidId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|bid|',l.LotId,'|',n.n)) AS uniqueidentifier))),
       l.LotId, BidNo = n.n,
       CompanyName = CONCAT(co.v, N' ', 1 + CAST(FLOOR(r.r2 * 40) AS int)),
       TaxId = RIGHT(CONCAT('00000000', CAST(FLOOR(r.r3 * 99999999) AS int)), 8),
       Amount = CAST(ROUND(l.Budget * (0.75 + 0.5 * r.r4), 2) AS decimal(18,2)),
       ExecutionTimeframe = CONCAT(1 + CAST(FLOOR(r.r5 * 12) AS int), N' Mois'),
       SubmissionDate = DATEADD(day, CAST(l.AgeDays * 0.6 AS int), l.CreatedAt)
INTO #b
FROM #l l
JOIN #n n ON n.n <= l.NBids
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|b|',l.LotId,'|',n.n))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0,
                    r3 = CAST(SUBSTRING(hh.h,5,2) AS int)/65536.0, r4 = CAST(SUBSTRING(hh.h,7,2) AS int)/65536.0,
                    r5 = CAST(SUBSTRING(hh.h,9,2) AS int)/65536.0) r
JOIN #w co ON co.list = 'co' AND co.i = 1 + CAST(FLOOR(r.r1 * @nCo) AS int)
WHERE l.StageIdx >= 6;   -- bids exist from AWARDING on

-- Lots of CONTRACTING DAOs are awarded to their lowest bid and get one market each
DROP TABLE IF EXISTS #a;
SELECT l.LotId, l.ProjectId, l.k, l.LotNo, l.CreatedAt, l.AgeDays, l.MarketStep,
       AwardedBidId = w.BidId,
       MarketId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|market|',l.LotId)) AS uniqueidentifier))),
       MarketStage = CASE WHEN l.MarketProg < .2 THEN N'CONTRACTING' WHEN l.MarketProg < .6 THEN N'EXECUTION'
                          WHEN l.MarketProg < .75 THEN N'RECEPTION' WHEN l.MarketProg < .9 THEN N'LIQUIDATION' ELSE N'CLOSED' END
INTO #a
FROM #l l
CROSS APPLY (SELECT TOP 1 b.BidId FROM #b b WHERE b.LotId = l.LotId ORDER BY b.Amount, b.BidNo) w
WHERE l.StageIdx = 7;
CREATE UNIQUE CLUSTERED INDEX ix_a ON #a(LotId);

INSERT Markets (Id, Reference, Stage, CreatedAt, UpdatedAt)
SELECT MarketId, CONCAT(RIGHT(CONCAT('0', 1 + (k + LotNo) % 99), 2), N'/', YEAR(DATEADD(day, 200, CreatedAt))), MarketStage,
       DATEADD(day, CASE WHEN AgeDays > 200 THEN 200 ELSE AgeDays END, CreatedAt),
       DATEADD(day, CASE WHEN AgeDays > 200 THEN 200 ELSE AgeDays END, CreatedAt)
FROM #a;

-- Contract flags: fully set once the market has left CONTRACTING, otherwise set up to MarketStep (NULL = not reached yet)
INSERT MarketContracts (MarketId, Content, SignedByST, BudgetApproved, MarketApproved, MarketVisa, ApprovalNotified,
                        PrestataireSigned, FinalGuaranteeUrl, ServiceOrderUrl, SignedByHolder, OsEffectiveDate, OsNotificationDate)
SELECT a.MarketId, N'',
       CAST(CASE WHEN x.s >= 1 THEN 1 ELSE 0 END AS bit),
       CASE WHEN x.s >= 4 THEN CAST(1 AS bit) END,
       CASE WHEN x.s >= 3 THEN CAST(1 AS bit) END,
       CASE WHEN x.s >= 5 THEN CAST(1 AS bit) END,
       CASE WHEN x.s >= 6 THEN CAST(1 AS bit) END,
       CASE WHEN x.s >= 7 THEN CAST(1 AS bit) END,
       CASE WHEN x.s >= 7 THEN N'#' END,
       CASE WHEN x.s >= 8 THEN N'#' END,
       CASE WHEN x.s >= 2 THEN CAST(1 AS bit) END,
       CASE WHEN x.s >= 8 THEN DATEADD(day, 240, a.CreatedAt) END,
       CASE WHEN x.s >= 8 THEN DATEADD(day, 235, a.CreatedAt) END
FROM #a a
CROSS APPLY (SELECT s = CASE WHEN a.MarketStage = N'CONTRACTING' THEN a.MarketStep ELSE 8 END) x;

INSERT Lots (Id, DaoId, LotNumber, Title, Description, EstimatedBudget, AwardedBidId, MarketId, CreatedAt, UpdatedAt)
SELECT l.LotId, l.DaoId, CAST(l.LotNo AS nvarchar(10)),
       CASE WHEN l.LotNo = 1 AND NOT EXISTS (SELECT 1 FROM #l l2 WHERE l2.DaoId = l.DaoId AND l2.LotNo = 2)
            THEN CONCAT(N'Lot unique - ', l.Item) ELSE CONCAT(N'Lot ', l.LotNo, N' - ', l.Item) END,
       CONCAT(N'Fourniture et livraison : ', l.Item, N'.'),
       l.Budget, a.AwardedBidId, a.MarketId, l.CreatedAt, l.CreatedAt
FROM #l l LEFT JOIN #a a ON a.LotId = l.LotId;

INSERT Bids (Id, CompanyName, TaxId, Amount, ExecutionTimeframe, SubmissionDate, Observations, LotId, CreatedAt, UpdatedAt)
SELECT BidId, CompanyName, TaxId, Amount, ExecutionTimeframe, SubmissionDate, N'', LotId, SubmissionDate, SubmissionDate FROM #b;

---------------------------------------------------------------------------------------------------
-- Revisions (polymorphic, ReviewableType = 'Dao', ReviewableId = DaoId)
---------------------------------------------------------------------------------------------------
DROP TABLE IF EXISTS #rv;
SELECT RevId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|rev|',p.k,'|',n.n)) AS uniqueidentifier))),
       p.ProjectId, p.DaoId, p.k, RevNo = n.n,
       FromRole = CASE WHEN n.n % 2 = 1 THEN N'SM' ELSE N'CE' END,
       Comment = rv.v,
       Treated = CAST(CASE WHEN p.StageIdx = 0 THEN 0 ELSE 1 END AS bit),
       RevDate = DATEADD(day, CAST(p.AgeDays * 0.1 * n.n AS int) + 1, p.CreatedAt)
INTO #rv
FROM #p p
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|rv|',p.k))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0) r
CROSS APPLY (SELECT cnt = CASE WHEN p.StageIdx = 0 THEN CASE WHEN r.r1 < .25 THEN 1 ELSE 0 END
                               ELSE CAST(FLOOR(POWER(r.r1, 2) * 4) AS int) END) c
JOIN #n n ON n.n <= c.cnt
JOIN #w rv ON rv.list = 'rev' AND rv.i = 1 + CAST(FLOOR(r.r2 * @nRev) AS int);

INSERT Revisions (Id, UserId, [From], Comment, [Date], Treated, CreatedAt, UpdatedAt, ReviewableId, ReviewableType)
SELECT rv.RevId, pr.UserId, rv.FromRole, rv.Comment, rv.RevDate, rv.Treated, rv.RevDate, rv.RevDate, rv.DaoId, N'Dao'
FROM #rv rv JOIN #pr pr ON pr.ProjectId = rv.ProjectId AND pr.Role = rv.FromRole;

---------------------------------------------------------------------------------------------------
-- ProjectHistories + Notifications
---------------------------------------------------------------------------------------------------
-- DAO-level actions: written when the DAO reaches StageIdx (Stage column = stage the row is filed under)
DROP TABLE IF EXISTS #act;
CREATE TABLE #act (StageIdx int, Seq int, Action nvarchar(200), Stage nvarchar(40), ActorRole nvarchar(20), NotifyRole nvarchar(20), Phrase nvarchar(200));
INSERT #act VALUES
 (0,1,N'DAO_CREATED',                  N'ELABORATION',              N'ST', NULL,   NULL),
 (0,2,N'DAO_DRAFT_SAVED',              N'ELABORATION',              N'ST', NULL,   NULL),
 (1,1,N'DAO_SUBMITTED_SM',             N'VALIDATION_SM',            N'ST', N'SM',  N'vous a été soumis pour validation.'),
 (2,1,N'DAO_SENT_TO_CE',               N'VALIDATION_CE',            N'SM', N'CE',  N'a été transmis au CE pour validation.'),
 (3,1,N'DAO_VALIDATED_CE',             N'VALIDATION_ESTIMATION_SB', N'CE', N'SB',  N'a été validé par le CE. Estimation à valider.'),
 (4,1,N'DAO_ESTIMATION_VALIDATED_SB',  N'READY_FOR_PUBLICATION',    N'SB', N'SM',  N'a reçu la validation de l''estimation par le SB.'),
 (4,2,N'DAO_SIGNED_SM',                N'READY_FOR_PUBLICATION',    N'SM', N'ST',  N'a été signé par le SM.'),
 (4,3,N'DAO_TRANSMITTED_COMMISSION',   N'READY_FOR_PUBLICATION',    N'SM', N'ST',  N'a été transmis à la commission.'),
 (5,1,N'TENDER_PUBLISHED',             N'TENDERING',                N'SM', N'ST',  N'a été publié.'),
 (6,1,N'BIDDING_CLOSED_OPENING_PLIS',  N'AWARDING',                 N'SM', N'ST',  N': ouverture des plis effectuée.'),
 (6,2,N'DEFINITIVE_JUDGEMENT',         N'AWARDING',                 N'SM', N'ST',  N': jugement définitif prononcé.'),
 (7,1,N'CONTRACTING_STARTED',          N'CONTRACTING',              N'SM', N'ST',  N'est passé à la contractualisation.');

-- Market-level actions: Step = position in the contract flow (matches MarketContracts flags / market stage)
DROP TABLE IF EXISTS #mact;
CREATE TABLE #mact (Step int, Action nvarchar(200), Stage nvarchar(40), ActorRole nvarchar(20), NotifyRole nvarchar(20), Phrase nvarchar(200));
INSERT #mact VALUES
 (1, N'CONTRACT_SIGNED_ST',           N'CONTRACTING', N'ST',  N'SM',  N'a été signé par le ST.'),
 (2, N'MARKET_SIGNED_HOLDER',         N'CONTRACTING', N'SM',  N'ST',  N'a été signé par le titulaire.'),
 (3, N'MARKET_APPROVED_SM',           N'CONTRACTING', N'SM',  N'ST',  N'a été approuvé.'),
 (4, N'Engagement budgétaire approuvé',N'CONTRACTING', N'SB',  N'SM',  N': engagement budgétaire approuvé.'),
 (5, N'MARKET_VISA_SM',               N'CONTRACTING', N'SM',  N'ST',  N'a reçu le visa.'),
 (6, N'APPROVAL_NOTIFIED_PROVIDER',   N'CONTRACTING', N'SM',  N'ST',  N': approbation notifiée au prestataire.'),
 (7, N'FINAL_GUARANTEE_CONFIRMED',    N'CONTRACTING', N'SM',  N'ST',  N': caution définitive confirmée.'),
 (8, N'SERVICE_ORDER_ISSUED',         N'EXECUTION',   N'ST',  N'SM',  N': ordre de service émis.'),
 (9, N'RECEPTION_REQUESTED',          N'RECEPTION',   N'ST',  N'SM',  N': réception demandée.'),
 (10,N'RECEPTION_COMMISSION_DESIGNATED',N'RECEPTION', N'SM',  N'ST',  N': commission de réception désignée.'),
 (11,N'PAYMENT_FILE_SENT_TO_SOR',     N'LIQUIDATION', N'SM',  N'SOR', N': dossier de paiement transmis.'),
 (12,N'PAYMENT_FILE_VALIDATED_SOR',   N'LIQUIDATION', N'SOR', N'TP',  N': dossier de paiement validé par le SOR.'),
 (13,N'PAYMENT_VALIDATED_TP',         N'CLOSED',      N'TP',  N'ST',  N': paiement validé par le TP.');

DROP TABLE IF EXISTS #h;
CREATE TABLE #h (HistId nvarchar(36) NOT NULL PRIMARY KEY, ProjectId nvarchar(450), k int, MarketId nvarchar(450) NULL,
                 Action nvarchar(400), Stage nvarchar(40), ActorId nvarchar(450), NotifyId nvarchar(450) NULL,
                 Phrase nvarchar(200) NULL, Subject nvarchar(400), Details nvarchar(400), Ts datetime2(7));

-- DAO actions: timestamps spread across the DAO's life proportionally to stage
INSERT #h
SELECT LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|hist|',p.k,'|',a.StageIdx,'|',a.Seq)) AS uniqueidentifier))),
       p.ProjectId, p.k, NULL,
       CASE WHEN a.Action = N'CONTRACTING_STARTED'
            THEN CONCAT(N'Passage à la contractualisation. ', p.NLots, N' marché(s) créé(s).')
            WHEN a.Action = N'DAO_SENT_TO_CE' THEN CONCAT(N'DAO_SENT_TO_CE Référence: ', RIGHT(CONCAT('0', 1 + p.k % 99), 2), N'/', YEAR(p.CreatedAt))
            ELSE a.Action END,
       a.Stage, act.UserId, nt.UserId, a.Phrase, CONCAT(N'Le DAO "', p.Title, N'" '), N'',
       DATEADD(minute, CAST(p.AgeDays * 1440.0 * (a.StageIdx + a.Seq * 0.1) / (p.StageIdx + 1.5) AS int), p.CreatedAt)
FROM #p p
JOIN #act a ON a.StageIdx <= p.StageIdx
JOIN #pr act ON act.ProjectId = p.ProjectId AND act.Role = a.ActorRole
LEFT JOIN #pr nt ON nt.ProjectId = p.ProjectId AND nt.Role = a.NotifyRole;

-- Revision returns
INSERT #h
SELECT LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|histrev|',rv.RevId)) AS uniqueidentifier))),
       rv.ProjectId, rv.k, NULL,
       CASE WHEN rv.FromRole = N'SM' THEN N'DAO_RETURNED_TO_ST' ELSE N'DAO_REVISION_REQUEST_CE' END,
       CASE WHEN rv.FromRole = N'SM' THEN N'ELABORATION' ELSE N'VALIDATION_SM' END,
       act.UserId, nt.UserId, N'a été retourné pour corrections.', CONCAT(N'Votre DAO "', p.Title, N'" '), rv.Comment, rv.RevDate
FROM #rv rv
JOIN #p p ON p.ProjectId = rv.ProjectId
JOIN #pr act ON act.ProjectId = rv.ProjectId AND act.Role = rv.FromRole
JOIN #pr nt  ON nt.ProjectId = rv.ProjectId AND nt.Role = N'ST';

-- Market actions, up to the step the market has reached
INSERT #h
SELECT LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|histm|',a.MarketId,'|',ma.Step)) AS uniqueidentifier))),
       a.ProjectId, a.k, a.MarketId, ma.Action, ma.Stage, act.UserId, nt.UserId, ma.Phrase,
       CONCAT(N'Le marché du lot ', a.LotNo, N' '), N'',
       DATEADD(day, CASE WHEN a.AgeDays > 200 THEN 200 ELSE a.AgeDays END
                    + CAST(ma.Step * (CASE WHEN a.AgeDays > 200 THEN a.AgeDays - 200 ELSE 1 END) / 14.0 AS int), a.CreatedAt)
FROM #a a
CROSS APPLY (SELECT reached = CASE a.MarketStage WHEN N'CONTRACTING' THEN a.MarketStep WHEN N'EXECUTION' THEN 8
                                                 WHEN N'RECEPTION' THEN 10 WHEN N'LIQUIDATION' THEN 12 ELSE 13 END) x
JOIN #mact ma ON ma.Step <= x.reached
JOIN #pr act ON act.ProjectId = a.ProjectId AND act.Role = ma.ActorRole
LEFT JOIN #pr nt ON nt.ProjectId = a.ProjectId AND nt.Role = ma.NotifyRole;

UPDATE #h SET Ts = @anchor WHERE Ts > @anchor;

-- Make every history timestamp unique (real ones are sub-millisecond apart; ties here come from minute
-- rounding and the anchor cap). The API orders history by timestamp alone, so ties would make response
-- order nondeterministic and the equivalence harness (scripts/api_snapshot.py) flaky.
WITH t AS (SELECT Ts, rn = ROW_NUMBER() OVER (PARTITION BY Ts ORDER BY HistId) FROM #h)
UPDATE t SET Ts = DATEADD(millisecond, rn - 1, Ts) WHERE rn > 1;

INSERT ProjectHistories (Id, Timestamp, ProjectId, UserId, Action, Stage, ActionDate, Details, EndDate, CreatedAt, UpdatedAt, MarketId)
SELECT HistId, Ts, ProjectId, ActorId, Action, Stage, Ts, Details, NULL, Ts, Ts, MarketId FROM #h;

INSERT Notifications (Id, UserId, ActorId, ProjectId, Message, IsRead, CreatedAt, UpdatedAt)
SELECT LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|notif|',h.HistId)) AS uniqueidentifier))),
       h.NotifyId, h.ActorId, h.ProjectId, CONCAT(h.Subject, h.Phrase),
       CAST(CASE WHEN DATEDIFF(day, h.Ts, @anchor) > 21 THEN CASE WHEN r.r1 < .95 THEN 1 ELSE 0 END
                 ELSE CASE WHEN r.r1 < .5 THEN 1 ELSE 0 END END AS bit),
       h.Ts, h.Ts
FROM #h h
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(HASHBYTES('SHA2_256', CONCAT(@seed,'|nr|',h.HistId)),1,2) AS int)/65536.0) r
WHERE h.NotifyId IS NOT NULL AND h.Phrase IS NOT NULL;

---------------------------------------------------------------------------------------------------
-- Documents (DocumentableType = 'Dao', DocumentableId = ProjectId; files are shared samples)
---------------------------------------------------------------------------------------------------
-- CPS, RC and Avis are required before a DAO leaves ELABORATION (SIGAO-3 required-documents-config.ts)
-- Category: 0 Cps, 1 Rc, 2 NoteDePresentation, 3 AvisDeLAppelDOffre, 4 Marche, 5 Os, 6 AccordDg, 7 Autre
DROP TABLE IF EXISTS #dc;
CREATE TABLE #dc (Category int, Name nvarchar(100), MinStage int, Share decimal(4,2));
INSERT #dc VALUES (0,N'cps.pdf',1,1),(1,N'rc.pdf',1,1),(2,N'note_de_presentation.pdf',1,.8),(3,N'avis.pdf',1,1),
                  (6,N'accord_dg.pdf',5,.5),(7,N'annexe_1.pdf',0,.4),(7,N'annexe_2.pdf',1,.2),(7,N'piece_complementaire.pdf',2,.15);

DROP TABLE IF EXISTS #d;
SELECT DocId = LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|doc|',p.k,'|',dc.Name)) AS uniqueidentifier))),
       p.ProjectId, dc.Category, dc.Name, UploadedBy = p.InitiatorId,
       Ts = DATEADD(day, CAST(p.AgeDays * 0.15 AS int), p.CreatedAt), r.r2
INTO #d
FROM #p p
JOIN #dc dc ON dc.MinStage <= p.StageIdx
CROSS APPLY (SELECT h = HASHBYTES('SHA2_256', CONCAT(@seed,'|d|',p.k,'|',dc.Name))) hh
CROSS APPLY (SELECT r1 = CAST(SUBSTRING(hh.h,1,2) AS int)/65536.0, r2 = CAST(SUBSTRING(hh.h,3,2) AS int)/65536.0) r
WHERE r.r1 < dc.Share;

-- Contract documents: market (Marche) per awarded lot, service order (Os) once executing; still keyed by ProjectId
INSERT #d
SELECT LOWER(CONVERT(nvarchar(36), CAST(HASHBYTES('MD5', CONCAT(@seed,'|docm|',a.MarketId,'|',c.Category)) AS uniqueidentifier))),
       a.ProjectId, c.Category, CONCAT(c.Prefix, N'_lot', a.LotNo, N'.pdf'), pr.UserId,
       DATEADD(day, CASE WHEN a.AgeDays > 200 THEN 200 ELSE a.AgeDays END, a.CreatedAt),
       CAST(SUBSTRING(HASHBYTES('SHA2_256', CONCAT(@seed,'|dm|',a.MarketId,'|',c.Category)),1,2) AS int)/65536.0
FROM #a a
JOIN #pr pr ON pr.ProjectId = a.ProjectId AND pr.Role = N'SM'
CROSS JOIN (VALUES (4, N'marche'), (5, N'ordre_de_service')) c(Category, Prefix)
WHERE c.Category = 4 OR a.MarketStage <> N'CONTRACTING';

-- Sizes match the sample files run.sh writes: small 200 KB (60%), medium 1 MB (30%), large 4 MB (10%)
INSERT Documents (Id, Name, Url, Size, Category, Type, DocumentableId, DocumentableType, Description, UploadedBy, CreatedAt, UpdatedAt)
SELECT DocId, Name,
       CONCAT(N'/', @docPrefix, N'/', z.f),
       z.sz, Category, N'application/pdf', ProjectId, N'Dao', NULL, UploadedBy, Ts, Ts
FROM #d
CROSS APPLY (SELECT f = CASE WHEN r2 < .6 THEN N'sample-200k.pdf' WHEN r2 < .9 THEN N'sample-1m.pdf' ELSE N'sample-4m.pdf' END,
                    sz = CASE WHEN r2 < .6 THEN 204800 WHEN r2 < .9 THEN 1048576 ELSE 4194304 END) z;

---------------------------------------------------------------------------------------------------
-- Finish
---------------------------------------------------------------------------------------------------
EXEC sp_updatestats;

SELECT tbl = t.name, [rows] = SUM(p.rows)
FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
WHERE t.name <> N'__EFMigrationsHistory'
GROUP BY t.name ORDER BY SUM(p.rows) DESC;

PRINT CONCAT('Generated in ', DATEDIFF(second, @t0, SYSUTCDATETIME()), ' s');
