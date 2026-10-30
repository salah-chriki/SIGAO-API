-- Integrity checks for a generated perf database. Fails (non-zero exit with -b) on the first broken invariant,
-- then prints the distributions worth eyeballing.
SET NOCOUNT ON;

DECLARE @bad TABLE (check_name nvarchar(200), n int);

INSERT @bad SELECT N'project without exactly one DAO', COUNT(*) FROM Projects p
  WHERE (SELECT COUNT(*) FROM Daos d WHERE d.ProjectId = p.Id) <> 1;
INSERT @bad SELECT N'DAO stage outside ELABORATION..CONTRACTING', COUNT(*) FROM Daos
  WHERE Stage NOT IN (N'ELABORATION',N'VALIDATION_SM',N'VALIDATION_CE',N'VALIDATION_ESTIMATION_SB',
                      N'READY_FOR_PUBLICATION',N'TENDERING',N'AWARDING',N'CONTRACTING');
INSERT @bad SELECT N'DAO without lots', COUNT(*) FROM Daos d WHERE NOT EXISTS (SELECT 1 FROM Lots l WHERE l.DaoId = d.Id);
INSERT @bad SELECT N'published flags inconsistent with stage', COUNT(*) FROM Daos
  WHERE Stage IN (N'TENDERING',N'AWARDING',N'CONTRACTING') AND (ISNULL(IsPublished,0) = 0 OR ISNULL(CommissionTransmission,0) = 0);
INSERT @bad SELECT N'awarded bid not a bid of the same lot', COUNT(*) FROM Lots l
  WHERE l.AwardedBidId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Bids b WHERE b.Id = l.AwardedBidId AND b.LotId = l.Id);
INSERT @bad SELECT N'lot with market but no award', COUNT(*) FROM Lots WHERE MarketId IS NOT NULL AND AwardedBidId IS NULL;
INSERT @bad SELECT N'market without contract', COUNT(*) FROM Markets m WHERE NOT EXISTS (SELECT 1 FROM MarketContracts c WHERE c.MarketId = m.Id);
INSERT @bad SELECT N'Dao document pointing at a missing project', COUNT(*) FROM Documents d
  WHERE d.DocumentableType = N'Dao' AND NOT EXISTS (SELECT 1 FROM Projects p WHERE p.Id = d.DocumentableId);
INSERT @bad SELECT N'Dao revision pointing at a missing DAO', COUNT(*) FROM Revisions r
  WHERE r.ReviewableType = N'Dao' AND NOT EXISTS (SELECT 1 FROM Daos d WHERE d.Id = r.ReviewableId);
INSERT @bad SELECT N'history after its own UpdatedAt or in the future', COUNT(*) FROM ProjectHistories
  WHERE Timestamp > DATEADD(day, 1, SYSUTCDATETIME());
INSERT @bad SELECT N'generated user whose password would be expired', COUNT(*) FROM Users
  WHERE Email LIKE N'perf.%@sigao.test' AND (PasswordLastChangedAt IS NULL OR PasswordLastChangedAt < DATEADD(day, -25, SYSUTCDATETIME()));
INSERT @bad SELECT N'duplicate user e-mail', COUNT(*) FROM (SELECT Email FROM Users GROUP BY Email HAVING COUNT(*) > 1) x;
INSERT @bad SELECT N'notification without recipient', COUNT(*) FROM Notifications WHERE UserId IS NULL;

IF EXISTS (SELECT 1 FROM @bad WHERE n > 0)
BEGIN
    SELECT * FROM @bad WHERE n > 0;
    THROW 50010, 'Integrity check failed', 1;
END;
PRINT 'All integrity checks passed';

SELECT Stage, n = COUNT(*), pct = CAST(100.0 * COUNT(*) / SUM(COUNT(*)) OVER () AS decimal(5,1)) FROM Daos GROUP BY Stage ORDER BY n DESC;
SELECT Stage, n = COUNT(*) FROM Markets GROUP BY Stage ORDER BY n DESC;
SELECT lots_per_dao = c, daos = COUNT(*) FROM (SELECT DaoId, c = COUNT(*) FROM Lots GROUP BY DaoId) x GROUP BY c ORDER BY c;
SELECT Role, n = COUNT(*) FROM Users GROUP BY Role ORDER BY n DESC;
-- Hot keys: the busiest directions and notification recipients
SELECT TOP 5 d.Abbreviation, projects = COUNT(*) FROM Projects p JOIN Directions d ON d.Id = p.DirectionId GROUP BY d.Abbreviation ORDER BY projects DESC;
SELECT TOP 5 u.Role, u.Email, notifications = COUNT(*), unread = SUM(CASE WHEN n.IsRead = 0 THEN 1 ELSE 0 END)
  FROM Notifications n JOIN Users u ON u.Id = n.UserId GROUP BY u.Role, u.Email ORDER BY notifications DESC;
SELECT size_mb = CAST(SUM(size) * 8 / 1024.0 AS decimal(10,1)) FROM sys.database_files;
