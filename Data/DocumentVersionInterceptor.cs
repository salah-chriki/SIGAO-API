using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Data
{
    /// <summary>
    /// Writes a <see cref="DocumentVersion"/> row, in the same SaveChanges, whenever a document is added or its file (Url)
    /// changes: upload, project creation with documents, replace-file, the metadata update that also takes a Url. One place
    /// instead of one per code path, so a new path cannot forget it. A file change that did not bump FileVersion gets the
    /// bump here, so a reading record of the old file never counts for the new one. The SHA-256 is taken from the stored
    /// bytes; a file that cannot be read is recorded without a hash (and logged), never refused here.
    /// </summary>
    public sealed class DocumentVersionInterceptor(
        IFileStorageService storage,
        IHttpContextAccessor http,
        ILogger<DocumentVersionInterceptor> logger) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context is AppDbContext db)
            {
                await RecordAsync(db);
            }
            return result;
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            if (eventData.Context is AppDbContext db)
            {
                RecordAsync(db).GetAwaiter().GetResult();
            }
            return result;
        }

        private async Task RecordAsync(AppDbContext db)
        {
            db.ChangeTracker.DetectChanges();
            var changed = db.ChangeTracker.Entries<Document>()
                .Where(e => e.State == EntityState.Added
                    || (e.State == EntityState.Modified
                        && !string.Equals(e.Property(d => d.Url).OriginalValue, e.Entity.Url, StringComparison.Ordinal)))
                .ToList();
            if (changed.Count == 0)
            {
                return;
            }

            var actor = http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            foreach (var entry in changed)
            {
                var document = entry.Entity;
                if (entry.State == EntityState.Modified && entry.Property(d => d.FileVersion).OriginalValue == document.FileVersion)
                {
                    document.FileVersion += 1;
                }

                var hash = await storage.CalculateFileHashAsync(document.Url);
                if (hash.Length == 0)
                {
                    logger.LogWarning("Document {DocumentId} version {Version} recorded without a hash: its file could not be read",
                        document.Id, document.FileVersion);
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
                    UploadedBy = actor ?? document.UploadedBy,
                });
            }
        }
    }
}
