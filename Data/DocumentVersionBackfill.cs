using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Data
{
    /// <summary>
    /// Gives every document that has no DocumentVersion row (uploaded before 2026-11-16) one row for its current file,
    /// marked Backfilled, with the SHA-256 of the bytes on disk. Earlier files of a replaced document were deleted by the
    /// old replace and cannot be rebuilt: the row keeps the document's real FileVersion number, so the gap shows. Files
    /// that cannot be read are reported (the row is written without a hash). Withdrawn documents included. Idempotent:
    /// runs on every `--migrate`, like <see cref="StageTransitionBackfill"/>.
    /// </summary>
    public static class DocumentVersionBackfill
    {
        public sealed record Outcome(int Rebuilt, int WithoutFile, int EarlierVersionsLost);

        public static async Task<Outcome> RunAsync(AppDbContext db, IFileStorageService storage, ILogger logger, bool dryRun, CancellationToken ct = default)
        {
            var missing = await db.Documents.IgnoreQueryFilters().AsNoTracking()
                .Where(d => !db.DocumentVersions.Any(v => v.DocumentId == d.Id))
                .ToListAsync(ct);
            var lost = missing.Sum(d => Math.Max(0, d.FileVersion - 1));
            if (missing.Count == 0 || dryRun)
            {
                logger.LogInformation("Document versions: {Count} document(s) to give a version row ({Lost} earlier file(s) already deleted){DryRun}.",
                    missing.Count, lost, dryRun ? " (dry run: nothing written)" : "");
                return new Outcome(missing.Count, 0, lost);
            }

            var withoutFile = 0;
            foreach (var document in missing)
            {
                var hash = await storage.CalculateFileHashAsync(document.Url);
                if (hash.Length == 0)
                {
                    withoutFile++;
                    logger.LogWarning("Document versions: document {DocumentId} ({Name}) has no readable file at {Url}",
                        document.Id, document.Name, document.Url);
                }
                db.DocumentVersions.Add(new DocumentVersion
                {
                    DocumentId = document.Id,
                    Number = document.FileVersion,
                    StoragePath = document.Url,
                    FileName = document.Name,
                    Size = document.Size,
                    ContentType = document.Type,
                    Sha256 = hash.Length == 0 ? null : hash,
                    UploadedBy = document.UploadedBy,
                    Backfilled = true,
                    CreatedAt = document.UpdatedAt,
                    UpdatedAt = document.UpdatedAt,
                });
            }
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Document versions: {Count} version row(s) rebuilt, {WithoutFile} without a readable file, {Lost} earlier file(s) already deleted before versioning.",
                missing.Count, withoutFile, lost);
            return new Outcome(missing.Count, withoutFile, lost);
        }

        /// <summary>
        /// Before migrating (dry run): how many documents still to be versioned have no file in the document storage. The
        /// real run hashes each file once and for all, so a file not in place yet (an existing database moved to a new
        /// server before its documents folder) would leave its version without a SHA-256 for good. Reads only Url, so it
        /// also runs on a schema from before versioning (<paramref name="versionsTableExists"/> false: every document).
        /// The deployment script stops on the warning it logs.
        /// </summary>
        public static async Task<int> CountMissingFilesAsync(AppDbContext db, IFileStorageService storage, ILogger logger, bool versionsTableExists, CancellationToken ct = default)
        {
            var documents = db.Documents.IgnoreQueryFilters().AsNoTracking();
            if (versionsTableExists) documents = documents.Where(d => !db.DocumentVersions.Any(v => v.DocumentId == d.Id));
            var urls = await documents.Select(d => d.Url).ToListAsync(ct);

            var missing = new List<string>();
            foreach (var url in urls)
            {
                if (!await storage.FileExistsAsync(url)) missing.Add(url);
            }
            if (missing.Count > 0)
            {
                logger.LogWarning("Document versions: {Missing} of {Count} document file(s) to version not found in the document storage (first: {Url}). Copy the documents folder in place before migrating, or their versions are recorded without a SHA-256.",
                    missing.Count, urls.Count, missing[0]);
            }
            return missing.Count;
        }
    }
}
