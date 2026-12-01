using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using sigao.api.Data;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>A refused review action: the HTTP status, a stable code and the message shown to the user.</summary>
    public sealed class ReviewRefusedException(int status, string code, string message) : Exception(message)
    {
        public int Status { get; } = status;
        public string Code { get; } = code;
    }

    public sealed record FindingInput(string Category, string? Reference, string Text);

    public sealed record ReviewRequest(int Version, string Decision, IReadOnlyList<FindingInput>? Findings, string? Note);

    public sealed record MissingPieceRequest(DocumentCategory Category, string Text, string? Reference);

    public sealed record AnswerRequest(string Text);

    public interface IDocumentReviewService
    {
        Task<object> DecideAsync(string documentId, string userId, string? role, ReviewRequest request);
        Task<object> ReportMissingAsync(string projectId, string userId, string? role, MissingPieceRequest request);
        Task<object> AnswerAsync(string findingId, string userId, string? role, AnswerRequest request);
        Task<object> DossierAsync(string projectId);
        Task<string?> ProjectOfFindingAsync(string findingId);
    }

    /// <summary>
    /// Per-version reviews (document versions, step 3). Every rule is checked here, on the server: the web app shows
    /// the same rules but never decides them. The stage gates that use these reviews are in <see cref="ReviewGates"/>.
    /// </summary>
    public sealed class DocumentReviewService(
        AppDbContext db,
        IDossierService dossier,
        IOptions<DocumentManagementOptions> options) : IDocumentReviewService
    {
        public const int MinTextLength = 5;

        public async Task<object> DecideAsync(string documentId, string userId, string? role, ReviewRequest request)
        {
            var (document, dao) = await DocumentAndDaoAsync(documentId);
            var stage = dao.Stage;
            EnsureReviewer(stage, role);
            if (!DossierPolicy.IsReviewedAt(stage, document.Category))
            {
                    throw new ReviewRefusedException(409, "NOT_REVIEWED_AT_STAGE",
                        $"À l'étape {stage}, la pièce « {DossierPolicy.Label(document.Category)} » n'est pas examinée.");
            }
            if (request.Version != document.FileVersion)
            {
                    throw new ReviewRefusedException(409, "VERSION_CHANGED",
                        $"Une nouvelle version (v{document.FileVersion}) a été déposée : examinez-la.");
            }

            var uploader = await db.DocumentVersions.AsNoTracking()
                .Where(v => v.DocumentId == document.Id && v.Number == document.FileVersion)
                .Select(v => v.UploadedBy).FirstOrDefaultAsync() ?? document.UploadedBy;
            if (uploader == userId)
                throw new ReviewRefusedException(403, "OWN_VERSION", "Vous ne pouvez pas examiner une version que vous avez déposée.");

            var read = await db.DocumentConsultations.AsNoTracking().AnyAsync(c =>
                c.DocumentId == document.Id && c.FileVersion == document.FileVersion && c.UserId == userId && c.Stage == stage);
            if (!read)
                throw new ReviewRefusedException(409, "NOT_READ", "Lisez d'abord cette version du document.");

            var decision = request.Decision?.Trim().ToLowerInvariant() ?? "";
            if (!ReviewDecisions.All.Contains(decision))
                throw Invalid("La décision doit être « conforme », « conforme avec réserves » ou « non conforme ».");
            var findings = (request.Findings ?? []).Select(Validated).ToList();
            if (decision == ReviewDecisions.Approved && findings.Count > 0)
                throw Invalid("Une pièce conforme n'a ni motif ni réserve : choisissez « conforme avec réserves ».");
            if (decision == ReviewDecisions.Rejected && findings.Count == 0)
                throw Invalid("Indiquez au moins un motif de non-conformité.");
            if (decision == ReviewDecisions.ApprovedWithReservations && findings.Count == 0)
                throw Invalid("Indiquez au moins une réserve.");
            var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            if (note?.Length > 2000) throw Invalid("La note dépasse 2000 caractères.");

            var name = await NameOfAsync(userId);
            var review = new DocumentReview
            {
                DocumentId = document.Id,
                ProjectId = dao.ProjectId,
                VersionNumber = document.FileVersion,
                Stage = stage,
                Decision = decision,
                ReviewerId = userId,
                ReviewerName = name,
                ReviewerRole = role,
                Note = note,
            };
            var kind = decision == ReviewDecisions.Rejected ? FindingKinds.Motif : FindingKinds.Reserve;
            review.Findings.AddRange(findings.Select(f => new ReviewFinding
            {
                ProjectId = dao.ProjectId,
                DocumentId = document.Id,
                VersionNumber = document.FileVersion,
                Stage = stage,
                Kind = kind,
                Category = f.Category,
                Reference = f.Reference,
                Text = f.Text,
                CreatedBy = userId,
                CreatedByName = name,
            }));
            db.DocumentReviews.Add(review);
            await db.SaveChangesAsync();
            await dossier.AuditAsync(AuditOperations.DocumentReview, document.Id, document.Name,
                new { projectId = dao.ProjectId, version = document.FileVersion, stage, decision, findings = findings.Count });
            return ToDto(review);
        }

        public async Task<object> ReportMissingAsync(string projectId, string userId, string? role, MissingPieceRequest request)
        {
            EnsureEnabled();
            var dao = await db.Daos.AsNoTracking().FirstOrDefaultAsync(d => d.ProjectId == projectId || d.Id == projectId)
                ?? throw new ReviewRefusedException(404, "DAO_NOT_FOUND", "Dossier introuvable.");
            EnsureReviewer(dao.Stage, role);
            if (!Enum.IsDefined(request.Category))
                throw Invalid("Catégorie de pièce inconnue.");
            if (await db.Documents.AnyAsync(d => d.DocumentableId == dao.ProjectId && d.Category == request.Category))
            {
                    throw new ReviewRefusedException(409, "PIECE_PRESENT",
                        $"Le dossier contient déjà « {DossierPolicy.Label(request.Category)} » : examinez-la plutôt.");
            }
            var input = Validated(new FindingInput(FindingCategories.Incomplete, request.Reference, request.Text));

            var finding = new ReviewFinding
            {
                ProjectId = dao.ProjectId,
                MissingCategory = request.Category,
                Stage = dao.Stage,
                Kind = FindingKinds.Missing,
                Category = input.Category,
                Reference = input.Reference,
                Text = input.Text,
                CreatedBy = userId,
                CreatedByName = await NameOfAsync(userId),
            };
            db.ReviewFindings.Add(finding);
            await db.SaveChangesAsync();
            await dossier.AuditAsync(AuditOperations.DocumentReview, dao.ProjectId, DossierPolicy.Label(request.Category),
                new { projectId = dao.ProjectId, stage = dao.Stage, missing = request.Category.ToString() });
            return ToDto(finding);
        }

        public async Task<object> AnswerAsync(string findingId, string userId, string? role, AnswerRequest request)
        {
            EnsureEnabled();
            var finding = await db.ReviewFindings.FirstOrDefaultAsync(f => f.Id == findingId)
                ?? throw new ReviewRefusedException(404, "FINDING_NOT_FOUND", "Point introuvable.");
            if (finding.Response != null)
                throw new ReviewRefusedException(409, "ALREADY_ANSWERED", "Ce point a déjà une réponse.");
            var dao = await db.Daos.AsNoTracking().FirstAsync(d => d.ProjectId == finding.ProjectId);
            if (DossierPolicy.IsFrozenStage(dao.Stage))
            {
                throw new ReviewRefusedException(403, "STAGE_LOCKED", DossierPolicy.FrozenRefusal);
            }
            if (!DossierPolicy.CanEdit(role, dao.Stage))
                throw new ReviewRefusedException(403, "STAGE_LOCKED", DossierPolicy.EditRefusal(role, dao.Stage));
            var text = (request.Text ?? "").Trim();
            if (text.Length < MinTextLength || text.Length > 2000)
                throw Invalid($"La réponse doit faire de {MinTextLength} à 2000 caractères.");

            int? withVersion = null;
            if (finding.Kind == FindingKinds.Missing)
            {
                if (!await db.Documents.AnyAsync(d => d.DocumentableId == finding.ProjectId && d.Category == finding.MissingCategory))
                    throw new ReviewRefusedException(409, "PIECE_STILL_MISSING", "Ajoutez d'abord la pièce manquante au dossier.");
            }
            else
            {
                // the next version answers the point; a withdrawn piece answers it by its absence
                var document = await db.Documents.IgnoreQueryFilters().AsNoTracking().FirstAsync(d => d.Id == finding.DocumentId);
                if (document.WithdrawnAt == null)
                {
                    if (document.FileVersion <= finding.VersionNumber)
                        throw new ReviewRefusedException(409, "NO_NEW_VERSION", "Déposez d'abord une nouvelle version de la pièce.");
                    withVersion = document.FileVersion;
                }
            }

            finding.Response = text;
            finding.RespondedWithVersion = withVersion;
            finding.RespondedBy = userId;
            finding.RespondedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await dossier.AuditAsync(AuditOperations.DocumentReview, finding.DocumentId ?? finding.ProjectId, null,
                new { projectId = finding.ProjectId, finding = finding.Id, answeredWithVersion = withVersion });
            return ToDto(finding);
        }

        public async Task<object> DossierAsync(string projectId)
        {
            var dao = await db.Daos.AsNoTracking().FirstOrDefaultAsync(d => d.ProjectId == projectId || d.Id == projectId)
                ?? throw new ReviewRefusedException(404, "DAO_NOT_FOUND", "Dossier introuvable.");
            var documents = await db.Documents.AsNoTracking()
                .Where(d => d.DocumentableId == dao.ProjectId && d.DocumentableType == nameof(Dao))
                .Select(d => new { d.Id, d.Name, d.Category, d.FileVersion }).ToListAsync();
            var reviews = await db.DocumentReviews.AsNoTracking().Include(r => r.Findings)
                .Where(r => r.ProjectId == dao.ProjectId).OrderBy(r => r.CreatedAt).ToListAsync();
            var missing = await db.ReviewFindings.AsNoTracking()
                .Where(f => f.ProjectId == dao.ProjectId && f.Kind == FindingKinds.Missing).OrderBy(f => f.CreatedAt).ToListAsync();

            return new
            {
                stage = dao.Stage,
                reviewStage = DossierPolicy.IsReviewStage(dao.Stage),
                reviewerRole = DossierPolicy.ReviewerRole(dao.Stage),
                reviewsRequired = options.Value.VersionReviewsRequired,
                documents = documents.Select(d =>
                {
                    var current = reviews.Where(r => r.DocumentId == d.Id && r.VersionNumber == d.FileVersion).ToList();
                    var here = current.LastOrDefault(r => r.Stage == dao.Stage);
                    return new
                    {
                        documentId = d.Id,
                        d.Name,
                        category = d.Category.ToString(),
                        currentVersion = d.FileVersion,
                        reviewedHere = DossierPolicy.IsReviewedAt(dao.Stage, d.Category),
                        requiredHere = DossierPolicy.IsReviewRequiredAt(dao.Stage, d.Category),
                        // the badge: the decision on the current version at this stage, else « en attente d'examen »
                        state = here?.Decision ?? (DossierPolicy.IsReviewedAt(dao.Stage, d.Category) ? "pending" : null),
                        decidedBy = here?.ReviewerName,
                        decidedAt = here?.CreatedAt,
                        // the latest decision on the current version at any stage (what the next stage sees)
                        lastDecision = current.Count == 0 ? null : new
                        {
                            stage = current[^1].Stage,
                            decision = current[^1].Decision,
                            by = current[^1].ReviewerName,
                            at = current[^1].CreatedAt,
                        },
                        openFindings = reviews.Where(r => r.DocumentId == d.Id).SelectMany(r => r.Findings)
                            .Count(f => f.Response == null),
                    };
                }),
                reviews = reviews.Select(ToDto),
                missing = missing.Select(ToDto),
            };
        }

        public Task<string?> ProjectOfFindingAsync(string findingId) =>
            db.ReviewFindings.AsNoTracking().Where(f => f.Id == findingId).Select(f => f.ProjectId).FirstOrDefaultAsync();

        private async Task<(Document Document, Dao Dao)> DocumentAndDaoAsync(string documentId)
        {
            EnsureEnabled();
            var document = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId)
                ?? throw new ReviewRefusedException(404, "DOCUMENT_NOT_FOUND", "Document introuvable.");
            var dao = await db.Daos.AsNoTracking().FirstOrDefaultAsync(d => d.ProjectId == document.DocumentableId || d.Id == document.DocumentableId)
                ?? throw new ReviewRefusedException(409, "NOT_A_DAO_DOCUMENT", "Ce document n'appartient pas à un dossier d'appel d'offres.");
            return (document, dao);
        }

        private void EnsureEnabled()
        {
            if (!dossier.Enabled)
                throw new ReviewRefusedException(409, "REVIEWS_DISABLED", "L'examen des pièces n'est pas activé.");
        }

        private static void EnsureReviewer(string stage, string? role)
        {
            var reviewer = DossierPolicy.ReviewerRole(stage)
                ?? throw new ReviewRefusedException(409, "NOT_A_REVIEW_STAGE", "Le dossier n'est pas à une étape de validation.");
            if (role != reviewer)
                throw new ReviewRefusedException(403, "NOT_STAGE_HOLDER", $"À l'étape {stage}, seul le rôle {reviewer} examine les pièces.");
        }

        private static FindingInput Validated(FindingInput f)
        {
            var category = f.Category?.Trim().ToLowerInvariant() ?? "";
            if (!FindingCategories.Labels.ContainsKey(category)) throw Invalid($"Catégorie de motif inconnue : « {f.Category} ».");
            var text = (f.Text ?? "").Trim();
            if (text.Length < MinTextLength || text.Length > 2000)
                throw Invalid($"Chaque motif ou réserve doit faire de {MinTextLength} à 2000 caractères.");
            var reference = string.IsNullOrWhiteSpace(f.Reference) ? null : f.Reference.Trim();
            if (reference?.Length > 200) throw Invalid("La référence dépasse 200 caractères.");
            return new FindingInput(category, reference, text);
        }

        private static ReviewRefusedException Invalid(string message) => new(400, "VALIDATION_ERROR", message);

        private Task<string?> NameOfAsync(string userId) =>
            db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync();

        private static object ToDto(DocumentReview r) => new
        {
            id = r.Id,
            documentId = r.DocumentId,
            version = r.VersionNumber,
            stage = r.Stage,
            decision = r.Decision,
            reviewerId = r.ReviewerId,
            reviewerName = r.ReviewerName,
            reviewerRole = r.ReviewerRole,
            note = r.Note,
            at = r.CreatedAt,
            findings = r.Findings.Select(ToDto),
        };

        private static object ToDto(ReviewFinding f) => new
        {
            id = f.Id,
            kind = f.Kind,
            documentId = f.DocumentId,
            version = f.VersionNumber,
            missingCategory = f.MissingCategory?.ToString(),
            stage = f.Stage,
            category = f.Category,
            categoryLabel = FindingCategories.Labels.GetValueOrDefault(f.Category, f.Category),
            reference = f.Reference,
            text = f.Text,
            createdByName = f.CreatedByName,
            at = f.CreatedAt,
            response = f.Response,
            respondedWithVersion = f.RespondedWithVersion,
            respondedAt = f.RespondedAt,
        };
    }
}
