using Microsoft.EntityFrameworkCore;

namespace sigao.api.Data
{
    /// <summary>
    /// The schema deployment step (`--migrate`): applies the pending EF Core migrations, each in its own transaction,
    /// under EF's migration lock, and reports what it did. It never drops anything the migrations themselves do not
    /// drop. The only data it writes: the stage moves of dossiers that have none, rebuilt from their history and marked
    /// « reconstitué » (StageTransitionBackfill, idempotent), and a version row with its SHA-256 for each document that
    /// has none (DocumentVersionBackfill, idempotent), and an archive record for each dossier already past
    /// contractualisation (DossierArchiveBackfill, idempotent). Take a backup first (scripts/ops/Backup-SigaoDatabase.ps1).
    /// </summary>
    public static class DatabaseMigrator
    {
        private static sigao.api.Services.IDossierArchiveService Archive(IServiceScope scope) =>
            scope.ServiceProvider.GetRequiredService<sigao.api.Services.IDossierArchiveService>();

        private static sigao.api.Interfaces.IFileStorageService Storage(IServiceScope scope) =>
            scope.ServiceProvider.GetRequiredService<sigao.api.Interfaces.IFileStorageService>();

        /// <summary>
        /// Migrations an older release applied that this build no longer has, on purpose. 20260223104114_AddOsDatesToContract
        /// never had a Designer file, so EF never ran it from this code: AddUserPermissions adds the same two columns.
        /// A database migrated by the release that still had it records it, and was refused as "migrated by a newer
        /// release".
        /// </summary>
        public static readonly string[] RetiredMigrations = ["20260223104114_AddOsDatesToContract"];

        public static async Task<int> RunAsync(IServiceProvider services, bool dryRun)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("sigao.api.Data.DatabaseMigrator");
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            try
            {
                // The database must exist already: creating one silently on a mistyped name would leave the real
                // database untouched and the API running on an empty copy.
                if (!await db.Database.CanConnectAsync())
                {
                    logger.LogError("Migration aborted: the database is unreachable or does not exist. Nothing was changed.");
                    return 1;
                }

                var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
                var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
                logger.LogInformation("Database has {AppliedCount} migration(s) applied, {PendingCount} pending: {Pending}",
                    applied.Count, pending.Count, pending);

                var unknown = applied.Except(db.Database.GetMigrations()).Except(RetiredMigrations).ToList();
                if (unknown.Count > 0)
                {
                    logger.LogError("Migration aborted: the database has migrations this build does not know ({Unknown}). "
                        + "It was migrated by a newer release; deploy that release or restore the matching backup.", unknown);
                    return 1;
                }

                if (dryRun || pending.Count == 0)
                {
                    if (pending.Count == 0) logger.LogInformation("Schema is up to date.");
                    else logger.LogInformation("Dry run: nothing was applied.");
                    // the rebuild needs the StageTransitions table: on a dry run with it still pending, only say so
                    if (pending.Count == 0) await StageTransitionBackfill.RunAsync(db, logger, dryRun);
                    if (pending.Count == 0) await DocumentVersionBackfill.RunAsync(db, Storage(scope), logger, dryRun);
                    if (pending.Count == 0) await DossierArchiveBackfill.RunAsync(db, Archive(scope), logger, dryRun);
                    if (dryRun)
                    {
                        var versionsTableExists = applied.Any(m => m.EndsWith("_DocumentVersionsAndWithdrawal", StringComparison.Ordinal));
                        await DocumentVersionBackfill.CountMissingFilesAsync(db, Storage(scope), logger, versionsTableExists);
                    }
                    return 0;
                }

                db.Database.SetCommandTimeout(TimeSpan.FromMinutes(10)); // index builds on a large table
                await db.Database.MigrateAsync();
                logger.LogInformation("Applied {PendingCount} migration(s). Schema is up to date.", pending.Count);
                await StageTransitionBackfill.RunAsync(db, logger, dryRun: false);
                await DocumentVersionBackfill.RunAsync(db, Storage(scope), logger, dryRun: false);
                await DossierArchiveBackfill.RunAsync(db, Archive(scope), logger, dryRun: false);
                return 0;
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException or DbUpdateException or TimeoutException)
            {
                logger.LogError(ex, "Migration failed. Each migration runs in its own transaction: the failed one was rolled back, earlier ones stay applied.");
                return 1;
            }
        }
    }
}
