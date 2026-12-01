using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using sigao.api.Data;
using sigao.api.Models;

namespace sigao.api.Services
{
    public interface IDossierService
    {
        /// <summary>DocumentManagement:DossierV2Enabled</summary>
        bool Enabled { get; }

        /// <summary>Null when the caller may change documents of this DAO now (or when v2 is off), else the reason.</summary>
        Task<string?> EditRefusalAsync(string projectOrDaoId);

        Task<DocumentConsultationDto> RecordConsultationAsync(Document document, string userId, string method);

        /// <summary>All reading records of the DAO's documents, or with currentFor only that user's records that still
        /// count: the document's current file version, read at the DAO's current stage.</summary>
        Task<IReadOnlyList<DocumentConsultationDto>> ConsultationsAsync(string projectId, string? currentFor = null);

        /// <summary>The document's events from AuditLogs, oldest first, with who did each.</summary>
        Task<IReadOnlyList<DocumentEventDto>> HistoryAsync(Document document);

        /// <summary>Throws DossierGateException when v2 is on and the DAO may not move from `fromStage` to `toStage` yet.</summary>
        Task EnsureStageChangeAllowedAsync(string projectId, string fromStage, string toStage, string? userId, string? role);

        /// <summary>Writes a document event to AuditLogs. Never throws: auditing must not break the request.</summary>
        Task AuditAsync(string operation, string resourceId, string? resourceName, object? metadata = null, string result = AuditResults.Success);
    }

    public class DocumentConsultationDto
    {
        public string DocumentId { get; set; } = string.Empty;
        public int FileVersion { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? UserRole { get; set; }
        public string Stage { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public DateTime ConsultedAt { get; set; }
    }

    /// <summary>One line of a document's history.</summary>
    public class DocumentEventDto
    {
        /// <summary>"upload", "replace", "update" or "read"</summary>
        public string Kind { get; set; } = string.Empty;
        public DateTime At { get; set; }
        public string? UserName { get; set; }
        public string? UserRole { get; set; }
        /// <summary>The file version the event produced (upload, replace) or concerned (read).</summary>
        public int? FileVersion { get; set; }
        /// <summary>What the event recorded (previous name, size, stage…), as written to the audit log.</summary>
        public System.Text.Json.Nodes.JsonNode? Details { get; set; }
    }

    public class DossierService(
        AppDbContext context,
        IOptions<DocumentManagementOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ILogger<DossierService> logger) : IDossierService
    {
        public bool Enabled => options.Value.DossierV2Enabled;

        private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;
        private string? Role => User?.FindFirst(ClaimTypes.Role)?.Value;

        private Task<Dao?> DaoOfAsync(string projectOrDaoId) =>
            context.Daos.AsNoTracking().FirstOrDefaultAsync(d => d.ProjectId == projectOrDaoId || d.Id == projectOrDaoId);

        public async Task<string?> EditRefusalAsync(string projectOrDaoId)
        {
            var dao = await DaoOfAsync(projectOrDaoId);
            if (dao == null) return null; // scope checks already answer unknown ids
            // archived: frozen for everyone, whatever the v2 flag (step 4)
            if (DossierPolicy.IsFrozenStage(dao.Stage)) return DossierPolicy.FrozenRefusal;
            if (!Enabled) return null;
            return DossierPolicy.CanEdit(Role, dao.Stage) ? null : DossierPolicy.EditRefusal(Role, dao.Stage);
        }

        public async Task<DocumentConsultationDto> RecordConsultationAsync(Document document, string userId, string method)
        {
            var dao = await DaoOfAsync(document.DocumentableId);
            var stage = dao?.Stage ?? "";
            var existing = await context.DocumentConsultations.FirstOrDefaultAsync(c =>
                c.DocumentId == document.Id && c.FileVersion == document.FileVersion && c.UserId == userId && c.Stage == stage);
            if (existing == null)
            {
                existing = new DocumentConsultation
                {
                    DocumentId = document.Id,
                    FileVersion = document.FileVersion,
                    UserId = userId,
                    UserName = await context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(),
                    UserRole = await context.Users.Where(u => u.Id == userId).Select(u => u.Role).FirstOrDefaultAsync(),
                    Stage = stage,
                    Method = method == "download" ? "download" : "preview",
                    ConsultedAt = DateTime.UtcNow,
                };
                context.DocumentConsultations.Add(existing);
                try
                {
                    await context.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    // two tabs recorded the same read at once: keep the first one
                    context.Entry(existing).State = EntityState.Detached;
                    existing = await context.DocumentConsultations.FirstAsync(c =>
                        c.DocumentId == document.Id && c.FileVersion == document.FileVersion && c.UserId == userId && c.Stage == stage);
                }
                await AuditAsync(AuditOperations.DocumentRead, document.Id, document.Name,
                    new { document.FileVersion, stage, method = existing.Method });
            }
            return ToDto(existing);
        }

        public async Task<IReadOnlyList<DocumentConsultationDto>> ConsultationsAsync(string projectId, string? currentFor = null)
        {
            var documents = context.Documents.Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao));
            var query = context.DocumentConsultations.AsNoTracking().Where(c => documents.Select(d => d.Id).Contains(c.DocumentId));
            if (currentFor != null)
            {
                var stage = (await DaoOfAsync(projectId))?.Stage ?? "";
                query = query.Where(c => c.UserId == currentFor && c.Stage == stage
                    && documents.Any(d => d.Id == c.DocumentId && d.FileVersion == c.FileVersion));
            }
            var rows = await query.OrderBy(c => c.ConsultedAt).ToListAsync();
            return rows.Select(ToDto).ToList();
        }

        private static readonly Dictionary<string, string> EventKinds = new()
        {
            [AuditOperations.DocumentUpload] = "upload",
            [AuditOperations.DocumentReplace] = "replace",
            [AuditOperations.DocumentUpdate] = "update",
            [AuditOperations.DocumentRead] = "read",
        };

        public async Task<IReadOnlyList<DocumentEventDto>> HistoryAsync(Document document)
        {
            var operations = EventKinds.Keys.ToList();
            var rows = await context.AuditLogs.AsNoTracking()
                .Where(a => a.ResourceType == nameof(Document) && a.ResourceId == document.Id
                    && a.Result == AuditResults.Success && operations.Contains(a.Operation))
                .OrderBy(a => a.Timestamp)
                .Select(a => new { a.Operation, a.Timestamp, a.UserId, a.UserRole, a.Metadata })
                .ToListAsync();
            var userIds = rows.Select(r => r.UserId).Distinct().ToList();
            var names = await context.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

            var events = new List<DocumentEventDto>();
            var version = 1;
            foreach (var row in rows)
            {
                System.Text.Json.Nodes.JsonNode? details = null;
                try { details = row.Metadata == null ? null : System.Text.Json.Nodes.JsonNode.Parse(row.Metadata); }
                catch (JsonException) { /* an entry that isn't JSON: shown without details */ }
                var kind = EventKinds[row.Operation];
                int? fileVersion = null;
                if (kind == "upload") fileVersion = version = 1;
                else if (kind == "replace")
                    // the entry holds the version it replaced
                    fileVersion = version = (ReadInt(details, "previousVersion") ?? version) + 1;
                else if (kind == "read") fileVersion = ReadInt(details, "FileVersion");
                events.Add(new DocumentEventDto
                {
                    Kind = kind,
                    At = DateTime.SpecifyKind(row.Timestamp, DateTimeKind.Utc),
                    UserName = names.GetValueOrDefault(row.UserId),
                    UserRole = row.UserRole,
                    FileVersion = fileVersion,
                    Details = details,
                });
            }
            return events;
        }

        private static int? ReadInt(System.Text.Json.Nodes.JsonNode? node, string property)
        {
            try { return node?[property]?.GetValue<int>(); }
            catch (Exception e) when (e is InvalidOperationException or FormatException) { return null; }
        }

        public async Task EnsureStageChangeAllowedAsync(string projectId, string fromStage, string toStage, string? userId, string? role)
        {
            if (!Enabled || fromStage == toStage || role == "Admin") return;

            if (DossierPolicy.IsSubmit(fromStage, toStage))
            {
                var present = await context.Documents.AsNoTracking()
                    .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao))
                    .Select(d => d.Category).Distinct().ToListAsync();
                var missing = DossierPolicy.RequiredToSubmit.Where(c => !present.Contains(c)).Select(DossierPolicy.Label).ToList();
                if (missing.Count > 0)
                {
                    throw new DossierGateException("DOSSIER_INCOMPLETE",
                        $"Le dossier est incomplet : il manque {string.Join(", ", missing)}.", missing);
                }
            }

            if (DossierPolicy.NeedsReads(fromStage, toStage) && userId != null)
            {
                var required = await context.Documents.AsNoTracking()
                    // a validator doesn't have to read what they uploaded themselves (same rule as the client's phase-gating)
                    .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao) && DossierPolicy.RequiredToRead.Contains(d.Category)
                        && d.UploadedBy != userId)
                    .Select(d => new { d.Id, d.Name, d.FileVersion })
                    .ToListAsync();
                var readIds = await context.DocumentConsultations.AsNoTracking()
                    .Where(c => c.UserId == userId && c.Stage == fromStage && required.Select(r => r.Id).Contains(c.DocumentId))
                    .Select(c => new { c.DocumentId, c.FileVersion })
                    .ToListAsync();
                var unread = required.Where(r => !readIds.Any(c => c.DocumentId == r.Id && c.FileVersion == r.FileVersion))
                    .Select(r => r.Name).ToList();
                if (unread.Count > 0)
                {
                    throw new DossierGateException("DOCUMENTS_NOT_READ",
                        $"Lisez d'abord tous les documents requis : {string.Join(", ", unread)}.", unread);
                }
            }

            await EnsureReviewGatesAsync(projectId, fromStage, toStage, userId);
        }

        private async Task EnsureReviewGatesAsync(string projectId, string fromStage, string toStage, string? userId) =>
            await ReviewGates.EnsureAsync(context, projectId, fromStage, toStage, userId, options.Value.VersionReviewsRequired);

        public async Task AuditAsync(string operation, string resourceId, string? resourceName, object? metadata = null, string result = AuditResults.Success)
        {
            try
            {
                var http = httpContextAccessor.HttpContext;
                context.AuditLogs.Add(new AuditLog
                {
                    Timestamp = DateTime.UtcNow,
                    UserId = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous",
                    UserEmail = User?.FindFirst(ClaimTypes.Email)?.Value,
                    UserRole = Role,
                    Operation = operation,
                    ResourceType = nameof(Document),
                    ResourceId = resourceId,
                    ResourceName = resourceName,
                    Result = result,
                    ClientIpAddress = http?.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = http?.Request.Headers.UserAgent.ToString(),
                    RequestId = http?.TraceIdentifier,
                    Metadata = metadata == null ? null : JsonSerializer.Serialize(metadata),
                    Category = AuditCategories.Document,
                    Severity = operation == AuditOperations.DocumentDelete ? AuditSeverity.Medium : AuditSeverity.Information,
                });
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not write audit entry {Operation} for {ResourceId}", operation, resourceId);
            }
        }

        private static DocumentConsultationDto ToDto(DocumentConsultation c) => new()
        {
            DocumentId = c.DocumentId,
            FileVersion = c.FileVersion,
            UserId = c.UserId,
            UserName = c.UserName,
            UserRole = c.UserRole,
            Stage = c.Stage,
            Method = c.Method,
            ConsultedAt = c.ConsultedAt,
        };
    }
}
