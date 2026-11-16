using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    public interface IDossierArchiveService
    {
        /// <summary>Writes the archive record if the dossier has none (idempotent). Uses the caller's DbContext and transaction.</summary>
        Task<DossierArchive> FreezeAsync(string projectId, string? actorId, string? fromStage, string toStage, bool backfilled = false);
        Task<JsonObject> ViewAsync(string projectId);
        Task<(byte[] Content, string FileName)?> ManifestFileAsync(string projectId);
        Task<JsonObject> VerifyAsync(string projectId);
        Task<JsonObject> SetLegalHoldAsync(string projectId, string userId, bool hold, string? reason);
        Task<(Stream Stream, string ContentType, string FileName, long Length, string? Sha256)?> OpenVersionAsync(string projectId, string documentId, int number);
        Task<bool> IsArchivedAsync(string projectId);
    }

    /// <summary>
    /// The archive of a dossier (document versions, step 4). The manifest lists every document of the dossier, withdrawn
    /// ones included, every version with its SHA-256, every review decision with its points and answers, and the stage
    /// moves. Frozen once, in canonical JSON with its own SHA-256; <see cref="VerifyAsync"/> re-reads every file and the
    /// manifest to prove nothing moved since.
    /// </summary>
    public sealed class DossierArchiveService(
        AppDbContext db,
        IFileStorageService storage,
        IDossierService dossier,
        TimeProvider clock) : IDossierArchiveService
    {
        private static readonly JsonSerializerOptions Canonical = new() { WriteIndented = false };

        public Task<bool> IsArchivedAsync(string projectId) => db.DossierArchives.AnyAsync(a => a.ProjectId == projectId);

        public async Task<DossierArchive> FreezeAsync(string projectId, string? actorId, string? fromStage, string toStage, bool backfilled = false)
        {
            var existing = await db.DossierArchives.FirstOrDefaultAsync(a => a.ProjectId == projectId);
            if (existing != null) return existing;

            var now = clock.GetUtcNow().UtcDateTime;
            var manifest = await BuildManifestAsync(projectId, now);
            // a contract exists only when contractualisation was gone through; AWARDING → CLOSED is an unsuccessful
            // tender even when markets were recorded at the award. Unknown path (backfill without moves): the markets decide.
            var awarded = fromStage != null
                ? fromStage == "CONTRACTING"
                : await db.Lots.AnyAsync(l => l.Dao!.ProjectId == projectId && l.MarketId != null);
            var json = manifest.ToJsonString(Canonical);
            var archive = new DossierArchive
            {
                ProjectId = projectId,
                FrozenAt = now,
                FrozenBy = actorId,
                FrozenFromStage = fromStage,
                FrozenToStage = toStage,
                RetentionCategory = awarded ? RetentionCategories.Marche : RetentionCategories.Infructueux,
                Manifest = json,
                ManifestSha256 = Sha(json),
                Backfilled = backfilled,
            };
            db.DossierArchives.Add(archive);
            await db.SaveChangesAsync();
            await dossier.AuditAsync(AuditOperations.DossierArchive, projectId, null,
                new { fromStage, toStage, archive.RetentionCategory, archive.ManifestSha256, backfilled });
            return archive;
        }

        public async Task<JsonObject> ViewAsync(string projectId)
        {
            var archive = await db.DossierArchives.AsNoTracking().FirstOrDefaultAsync(a => a.ProjectId == projectId);
            // before the freeze the view shows the live manifest, marked as not archived
            var manifest = archive != null
                ? JsonNode.Parse(archive.Manifest)!.AsObject()
                : await BuildManifestAsync(projectId, clock.GetUtcNow().UtcDateTime);
            return new JsonObject
            {
                ["archived"] = archive != null,
                ["frozenAt"] = archive?.FrozenAt,
                ["frozenToStage"] = archive?.FrozenToStage,
                ["retentionCategory"] = archive?.RetentionCategory,
                ["manifestSha256"] = archive?.ManifestSha256,
                ["backfilled"] = archive?.Backfilled,
                ["legalHold"] = archive?.LegalHold ?? false,
                ["legalHoldReason"] = archive?.LegalHoldReason,
                ["legalHoldAt"] = archive?.LegalHoldAt,
                ["manifest"] = manifest,
            };
        }

        public async Task<(byte[] Content, string FileName)?> ManifestFileAsync(string projectId)
        {
            var archive = await db.DossierArchives.AsNoTracking().FirstOrDefaultAsync(a => a.ProjectId == projectId);
            if (archive == null) return null;
            var reference = await db.Daos.AsNoTracking().Where(d => d.ProjectId == projectId).Select(d => d.Reference).FirstOrDefaultAsync();
            var name = string.Concat((reference ?? projectId).Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-'));
            // the stored bytes exactly: their SHA-256 is the one recorded
            return (Encoding.UTF8.GetBytes(archive.Manifest), $"sigao-archive-{name}.json");
        }

        public async Task<JsonObject> VerifyAsync(string projectId)
        {
            var archive = await db.DossierArchives.AsNoTracking().FirstOrDefaultAsync(a => a.ProjectId == projectId)
                ?? throw new KeyNotFoundException("NOT_ARCHIVED");
            var manifestIntact = Sha(archive.Manifest) == archive.ManifestSha256;
            var files = new JsonArray();
            var problems = 0;
            foreach (var document in JsonNode.Parse(archive.Manifest)!["documents"]!.AsArray())
            {
                foreach (var version in document!["versions"]!.AsArray())
                {
                    var expected = version!["sha256"]?.GetValue<string>();
                    var path = await db.DocumentVersions.AsNoTracking()
                        .Where(v => v.DocumentId == document["id"]!.GetValue<string>() && v.Number == version["number"]!.GetValue<int>())
                        .Select(v => v.StoragePath).FirstOrDefaultAsync();
                    var actual = path == null ? "" : await storage.CalculateFileHashAsync(path);
                    var status = actual.Length == 0 ? "missing" : expected == null ? "unhashed" : actual == expected ? "ok" : "mismatch";
                    if (status != "ok") problems++;
                    files.Add(new JsonObject
                    {
                        ["documentId"] = document["id"]!.GetValue<string>(),
                        ["name"] = version["fileName"]!.GetValue<string>(),
                        ["version"] = version["number"]!.GetValue<int>(),
                        ["status"] = status,
                    });
                }
            }
            return new JsonObject
            {
                ["checkedAt"] = clock.GetUtcNow().UtcDateTime,
                ["manifestIntact"] = manifestIntact,
                ["intact"] = manifestIntact && problems == 0,
                ["problems"] = problems,
                ["files"] = files,
            };
        }

        public async Task<JsonObject> SetLegalHoldAsync(string projectId, string userId, bool hold, string? reason)
        {
            var archive = await db.DossierArchives.FirstOrDefaultAsync(a => a.ProjectId == projectId)
                ?? throw new KeyNotFoundException("NOT_ARCHIVED");
            var text = reason?.Trim() ?? "";
            if (text.Length < 5 || text.Length > 1000)
                throw new ArgumentException("Indiquez le motif (5 à 1000 caractères).");
            archive.LegalHold = hold;
            archive.LegalHoldReason = text;
            archive.LegalHoldBy = userId;
            archive.LegalHoldAt = clock.GetUtcNow().UtcDateTime;
            archive.UpdatedAt = archive.LegalHoldAt.Value;
            await db.SaveChangesAsync();
            await dossier.AuditAsync(AuditOperations.DossierLegalHold, projectId, null, new { hold, reason = text });
            return new JsonObject { ["legalHold"] = hold, ["legalHoldReason"] = text, ["legalHoldAt"] = archive.LegalHoldAt };
        }

        public async Task<(Stream Stream, string ContentType, string FileName, long Length, string? Sha256)?> OpenVersionAsync(string projectId, string documentId, int number)
        {
            // withdrawn documents included: the archive shows everything the dossier had
            var belongs = await db.Documents.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(d => d.Id == documentId && d.DocumentableId == projectId);
            if (!belongs) return null;
            var version = await db.DocumentVersions.AsNoTracking().FirstOrDefaultAsync(v => v.DocumentId == documentId && v.Number == number);
            if (version == null) return null;
            var info = await storage.GetFileInfoAsync(version.StoragePath);
            var stream = info == null ? null : await storage.GetFileStreamAsync(version.StoragePath);
            if (info == null || stream == null) return null;
            return (stream, version.ContentType ?? storage.GetMimeType(version.StoragePath), version.FileName, info.Length, version.Sha256);
        }

        private async Task<JsonObject> BuildManifestAsync(string projectId, DateTime at)
        {
            var dao = await db.Daos.AsNoTracking().FirstOrDefaultAsync(d => d.ProjectId == projectId);
            var documents = await db.Documents.IgnoreQueryFilters().AsNoTracking()
                .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao))
                .OrderBy(d => d.CreatedAt).ThenBy(d => d.Id).ToListAsync();
            var ids = documents.Select(d => d.Id).ToList();
            var versions = await db.DocumentVersions.AsNoTracking().Where(v => ids.Contains(v.DocumentId)).ToListAsync();
            var reviews = await db.DocumentReviews.AsNoTracking().Include(r => r.Findings)
                .Where(r => r.ProjectId == projectId).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).ToListAsync();
            var missing = await db.ReviewFindings.AsNoTracking()
                .Where(f => f.ProjectId == projectId && f.Kind == FindingKinds.Missing).OrderBy(f => f.CreatedAt).ThenBy(f => f.Id).ToListAsync();
            var moves = await db.StageTransitions.AsNoTracking().Where(t => t.ProjectId == projectId)
                .OrderBy(t => t.At).ThenBy(t => t.RecordedAt).ToListAsync();
            var people = versions.Select(v => v.UploadedBy).Concat(documents.Select(d => d.WithdrawnBy))
                .Concat(moves.Select(m => m.ActorId)).Where(u => u != null).Distinct().ToList();
            var names = await db.Users.AsNoTracking().Where(u => people.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName);
            string? NameOf(string? id) => id != null && names.TryGetValue(id, out var n) ? n : null;

            return new JsonObject
            {
                ["format"] = "sigao-dossier-archive/1",
                ["builtAt"] = at,
                ["projectId"] = projectId,
                ["daoReference"] = dao?.Reference,
                ["daoTitle"] = dao?.Title,
                ["stage"] = dao?.Stage,
                ["stageMoves"] = new JsonArray(moves.Select(m => (JsonNode)new JsonObject
                {
                    ["from"] = m.FromStage,
                    ["to"] = m.ToStage,
                    ["at"] = m.At,
                    ["kind"] = m.Kind,
                    ["by"] = NameOf(m.ActorId),
                    ["role"] = m.ActorRole,
                    ["remark"] = m.Remark,
                }).ToArray()),
                ["documents"] = new JsonArray(documents.Select(d => (JsonNode)new JsonObject
                {
                    ["id"] = d.Id,
                    ["name"] = d.Name,
                    ["category"] = d.Category.ToString(),
                    ["currentVersion"] = d.FileVersion,
                    ["withdrawn"] = d.WithdrawnAt == null ? null : new JsonObject
                    {
                        ["at"] = d.WithdrawnAt,
                        ["by"] = NameOf(d.WithdrawnBy),
                        ["reason"] = d.WithdrawalReason,
                    },
                    // versions lost before 2026-11-16 (the old replace deleted them) show as the gap below the first number
                    ["versions"] = new JsonArray(versions.Where(v => v.DocumentId == d.Id).OrderBy(v => v.Number).Select(v => (JsonNode)new JsonObject
                    {
                        ["number"] = v.Number,
                        ["fileName"] = v.FileName,
                        ["size"] = v.Size,
                        ["contentType"] = v.ContentType,
                        ["sha256"] = v.Sha256,
                        ["uploadedBy"] = NameOf(v.UploadedBy),
                        ["recordedAt"] = v.CreatedAt,
                        ["backfilled"] = v.Backfilled,
                    }).ToArray()),
                    ["reviews"] = new JsonArray(reviews.Where(r => r.DocumentId == d.Id).Select(r => (JsonNode)new JsonObject
                    {
                        ["version"] = r.VersionNumber,
                        ["stage"] = r.Stage,
                        ["decision"] = r.Decision,
                        ["by"] = r.ReviewerName,
                        ["role"] = r.ReviewerRole,
                        ["at"] = r.CreatedAt,
                        ["note"] = r.Note,
                        ["findings"] = new JsonArray(r.Findings.OrderBy(f => f.CreatedAt).ThenBy(f => f.Id).Select(Finding).ToArray()),
                    }).ToArray()),
                }).ToArray()),
                ["missingPieces"] = new JsonArray(missing.Select(Finding).ToArray()),
            };
        }

        private static JsonNode Finding(ReviewFinding f) => new JsonObject
        {
            ["kind"] = f.Kind,
            ["missingCategory"] = f.MissingCategory?.ToString(),
            ["category"] = f.Category,
            ["reference"] = f.Reference,
            ["text"] = f.Text,
            ["by"] = f.CreatedByName,
            ["at"] = f.CreatedAt,
            ["response"] = f.Response,
            ["respondedWithVersion"] = f.RespondedWithVersion,
            ["respondedAt"] = f.RespondedAt,
        };

        private static string Sha(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
