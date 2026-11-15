using Microsoft.EntityFrameworkCore;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Data
{
    /// <summary>
    /// Rebuilds the stage moves of the dossiers that have none (created before the StageTransitions table) from their
    /// history (StageTransitionRules.Rebuild). Every row it writes is marked Reconstructed and shown « reconstitué ».
    /// Idempotent: a dossier that already has a move is never touched, so it can run on every `--migrate`.
    /// </summary>
    public static class StageTransitionBackfill
    {
        private const int Batch = 200;

        /// <returns>How many dossiers were rebuilt (or would be, on a dry run).</returns>
        public static async Task<int> RunAsync(AppDbContext db, ILogger logger, bool dryRun, CancellationToken ct = default)
        {
            var missing = await db.Projects.AsNoTracking()
                .Where(p => p.Dao != null && !db.StageTransitions.Any(t => t.ProjectId == p.Id))
                .Select(p => p.Id)
                .ToListAsync(ct);
            if (missing.Count == 0 || dryRun)
            {
                logger.LogInformation("Stage transitions: {Count} dossier(s) to rebuild from their history{DryRun}.",
                    missing.Count, dryRun ? " (dry run: nothing written)" : "");
                return missing.Count;
            }

            var now = DateTime.UtcNow;
            var rows = 0;
            foreach (var chunk in missing.Chunk(Batch))
            {
                var ids = chunk.ToList();
                var projects = await db.Projects.AsNoTracking()
                    .Where(p => ids.Contains(p.Id))
                    .Select(p => new { p.Id, p.CreatedAt, Stage = p.Dao!.Stage })
                    .ToListAsync(ct);
                var history = (await db.ProjectHistories.AsNoTracking()
                        .Where(h => h.ProjectId != null && ids.Contains(h.ProjectId))
                        .Select(h => new
                        {
                            ProjectId = h.ProjectId!,
                            h.Id,
                            h.Action,
                            h.Details,
                            h.ActionDate,
                            h.Timestamp,
                            h.UserId,
                            Role = h.ActorRole ?? (h.User != null ? h.User.Role : null),
                        })
                        .ToListAsync(ct))
                    .ToLookup(h => h.ProjectId);

                foreach (var p in projects)
                {
                    var events = history[p.Id].Select(h =>
                        new StageTransitionRules.HistoryEvent(h.Id, h.Action, h.Details, h.ActionDate, h.Timestamp, h.UserId, h.Role));
                    var moves = StageTransitionRules.Rebuild(p.Id, p.CreatedAt, p.Stage, events, now);
                    db.StageTransitions.AddRange(moves);
                    rows += moves.Count;
                }
                await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear();
            }
            logger.LogInformation("Stage transitions: rebuilt {Rows} move(s) for {Count} dossier(s), marked « reconstitué ».", rows, missing.Count);
            return missing.Count;
        }
    }
}
