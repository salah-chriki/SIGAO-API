using Microsoft.EntityFrameworkCore;
using sigao.api.Services;

namespace sigao.api.Data
{
    /// <summary>
    /// Archives the dossiers already past contractualisation that have no archive record (they got there before
    /// 2026-11-16), marked Backfilled: their manifest is built from what is left (earlier versions of replaced files and
    /// deleted documents were lost before versioning). Runs after <see cref="DocumentVersionBackfill"/> on every
    /// `--migrate`; idempotent.
    /// </summary>
    public static class DossierArchiveBackfill
    {
        public static async Task<int> RunAsync(AppDbContext db, IDossierArchiveService archive, ILogger logger, bool dryRun)
        {
            var frozen = new[] { "EXECUTION", "RECEPTION", "LIQUIDATION", "CLOSED" };
            var missing = await db.Daos.AsNoTracking()
                .Where(d => frozen.Contains(d.Stage) && !db.DossierArchives.Any(a => a.ProjectId == d.ProjectId))
                .Select(d => new { d.ProjectId, d.Stage })
                .ToListAsync();
            logger.LogInformation("Dossier archives: {Count} dossier(s) past contractualisation to archive{DryRun}.",
                missing.Count, dryRun ? " (dry run: nothing written)" : "");
            if (dryRun) return missing.Count;
            foreach (var dossier in missing)
            {
                var from = await db.StageTransitions.AsNoTracking().Where(t => t.ProjectId == dossier.ProjectId && t.ToStage == dossier.Stage)
                    .OrderByDescending(t => t.At).Select(t => t.FromStage).FirstOrDefaultAsync();
                await archive.FreezeAsync(dossier.ProjectId, null, from, dossier.Stage, backfilled: true);
            }
            return missing.Count;
        }
    }
}
