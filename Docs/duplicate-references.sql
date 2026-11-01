-- Duplicate DAO and market references, for arbitration before the unique indexes of migration
-- 20261101093850_UniqueReferences can be created (audit R17). Read-only.
--   sqlcmd -S <server> -d <db> -E -C -f 65001 -W -s "|" -i Docs/duplicate-references.sql
SET NOCOUNT ON;

SELECT d.Reference, d.ProjectId, d.Title, d.Stage, p.CreatedAt
FROM Daos d
JOIN Projects p ON p.Id = d.ProjectId
WHERE d.Reference IN (SELECT Reference FROM Daos WHERE Reference IS NOT NULL AND Reference <> N''
                      GROUP BY Reference HAVING COUNT(*) > 1)
ORDER BY d.Reference, p.CreatedAt;

SELECT m.Reference, m.Id AS MarketId, m.Stage, m.CreatedAt
FROM Markets m
WHERE m.Reference IN (SELECT Reference FROM Markets WHERE Reference IS NOT NULL AND Reference <> N''
                      GROUP BY Reference HAVING COUNT(*) > 1)
ORDER BY m.Reference, m.CreatedAt;
