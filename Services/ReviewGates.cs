using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    /// <summary>
    /// The stage-move rules that use per-version reviews (document versions, step 3), called by
    /// <see cref="DossierService.EnsureStageChangeAllowedAsync"/> with the other dossier gates:
    /// <list type="bullet">
    /// <item>always: no forward move from a review stage while a reviewed piece's current version is « non conforme »
    /// there (it has to go back for correction);</item>
    /// <item>always: resubmitting to the SM needs an answer to every open motif and missing piece;</item>
    /// <item>when reviews are required (DocumentManagement:VersionReviewsRequired): every required piece has a decision
    /// before the reviewer moves the DAO on, and a return for correction names a « non conforme » version or a missing
    /// piece.</item>
    /// </list>
    /// </summary>
    public static class ReviewGates
    {
        public static async Task EnsureAsync(AppDbContext db, string projectId, string from, string to, string? userId, bool reviewsRequired)
        {
            if (DossierPolicy.NeedsReads(from, to) && DossierPolicy.IsReviewStage(from))
            {
                var pieces = await PiecesAsync(db, projectId, from);
                var rejected = pieces.Where(p => p.Decision == ReviewDecisions.Rejected).Select(p => p.Name).ToList();
                if (rejected.Count > 0)
                {
                    throw new DossierGateException("DOCUMENTS_REJECTED",
                        $"Des pièces sont non conformes : renvoyez le dossier pour correction ({string.Join(", ", rejected)}).", rejected);
                }
                if (reviewsRequired)
                {
                    // a reviewer never decides on a version they uploaded: those pieces are not theirs to clear
                    var undecided = pieces.Where(p => p.Required && p.Decision == null && p.Uploader != userId).Select(p => p.Name).ToList();
                    if (undecided.Count > 0)
                    {
                        throw new DossierGateException("DOCUMENTS_NOT_REVIEWED",
                            $"Rendez d'abord une décision sur chaque pièce : {string.Join(", ", undecided)}.", undecided);
                    }
                }
            }

            if (reviewsRequired && DossierPolicy.IsReviewStage(from) && StageTransitionRules.KindOf(from, to) == StageTransitionKinds.Return)
            {
                var pieces = await PiecesAsync(db, projectId, from);
                var openMissing = await db.ReviewFindings.AsNoTracking().AnyAsync(f =>
                    f.ProjectId == projectId && f.Kind == FindingKinds.Missing && f.Stage == from && f.Response == null);
                if (!openMissing && pieces.All(p => p.Decision != ReviewDecisions.Rejected))
                {
                    throw new DossierGateException("RETURN_WITHOUT_FINDING",
                        "Pour renvoyer le dossier, déclarez au moins une pièce non conforme ou une pièce manquante.", []);
                }
            }

            if (DossierPolicy.IsSubmit(from, to))
            {
                var open = await db.ReviewFindings.AsNoTracking()
                    .Where(f => f.ProjectId == projectId && f.Response == null
                        && (f.Kind == FindingKinds.Motif || f.Kind == FindingKinds.Missing))
                    .Select(f => new { f.Kind, f.DocumentId, f.MissingCategory, f.Text })
                    .ToListAsync();
                // a motif on a piece withdrawn since then needs no answer: the piece is gone
                var present = await db.Documents.AsNoTracking().Where(d => d.DocumentableId == projectId).Select(d => d.Id).ToListAsync();
                var unanswered = open
                    .Where(f => f.Kind == FindingKinds.Missing || present.Contains(f.DocumentId!))
                    .Select(f => f.Kind == FindingKinds.Missing ? $"pièce manquante : {DossierPolicy.Label(f.MissingCategory!.Value)}" : f.Text)
                    .ToList();
                if (unanswered.Count > 0)
                {
                    throw new DossierGateException("FINDINGS_UNANSWERED",
                        $"Répondez d'abord à chaque motif de non-conformité ({unanswered.Count}).", unanswered);
                }
            }
        }

        private sealed record Piece(string Name, bool Required, string? Decision, string? Uploader);

        /// <summary>The pieces reviewed at the stage, with the latest decision on their current version there.</summary>
        private static async Task<List<Piece>> PiecesAsync(AppDbContext db, string projectId, string stage)
        {
            var documents = await db.Documents.AsNoTracking()
                .Where(d => d.DocumentableId == projectId && d.DocumentableType == nameof(Dao))
                .Select(d => new { d.Id, d.Name, d.Category, d.FileVersion, d.UploadedBy })
                .ToListAsync();
            documents = documents.Where(d => DossierPolicy.IsReviewedAt(stage, d.Category)).ToList();
            var ids = documents.Select(d => d.Id).ToList();
            var reviews = await db.DocumentReviews.AsNoTracking()
                .Where(r => ids.Contains(r.DocumentId) && r.Stage == stage)
                .Select(r => new { r.DocumentId, r.VersionNumber, r.Decision, r.CreatedAt })
                .ToListAsync();
            var uploaders = await db.DocumentVersions.AsNoTracking()
                .Where(v => ids.Contains(v.DocumentId))
                .Select(v => new { v.DocumentId, v.Number, v.UploadedBy })
                .ToListAsync();
            return documents.Select(d => new Piece(
                d.Name,
                DossierPolicy.IsReviewRequiredAt(stage, d.Category),
                reviews.Where(r => r.DocumentId == d.Id && r.VersionNumber == d.FileVersion).OrderBy(r => r.CreatedAt).LastOrDefault()?.Decision,
                uploaders.FirstOrDefault(v => v.DocumentId == d.Id && v.Number == d.FileVersion)?.UploadedBy ?? d.UploadedBy)).ToList();
        }
    }
}
