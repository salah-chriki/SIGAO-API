using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// A decision on one version of a document, by the role that holds the dossier at a review stage (document versions,
    /// step 3, 2026-11-16; decisions 1–3 of DOCUMENT-VERSIONS-EVIDENCE-2026-11-16.md). Append-only: a reviewer who changes
    /// their mind adds a row, and the latest row for (document, version, stage) is the decision. A new version never
    /// inherits a decision: it starts « en attente d'examen » at every stage.
    /// </summary>
    public class DocumentReview : BaseEntity
    {
        [Required, MaxLength(450)] public string DocumentId { get; set; } = string.Empty;

        /// <summary>The dossier (project id), so a dossier's reviews are read without joining the documents.</summary>
        [Required, MaxLength(450)] public string ProjectId { get; set; } = string.Empty;

        /// <summary>The version decided on (Document.FileVersion at the time).</summary>
        public int VersionNumber { get; set; }

        /// <summary>The review stage the decision belongs to (VALIDATION_SM, VALIDATION_CE, VALIDATION_ESTIMATION_SB).</summary>
        [Required, MaxLength(64)] public string Stage { get; set; } = string.Empty;

        /// <summary>One of <see cref="ReviewDecisions"/>.</summary>
        [Required, MaxLength(40)] public string Decision { get; set; } = string.Empty;

        [Required, MaxLength(450)] public string ReviewerId { get; set; } = string.Empty;
        [MaxLength(255)] public string? ReviewerName { get; set; }
        [MaxLength(50)] public string? ReviewerRole { get; set; }

        /// <summary>An optional summary; the reasons are the findings.</summary>
        [MaxLength(2000)] public string? Note { get; set; }

        public List<ReviewFinding> Findings { get; set; } = [];
    }

    /// <summary>
    /// A point the dossier must answer: a motif of a « non conforme » decision, a réserve of a « conforme avec réserves »
    /// one, or a missing piece (no review, no document: a category the dossier lacks). Answered by the editor with the
    /// next version (or, for a missing piece, by adding the piece).
    /// </summary>
    public class ReviewFinding : BaseEntity
    {
        /// <summary>The decision it belongs to; null for a missing piece.</summary>
        [MaxLength(450)] public string? ReviewId { get; set; }
        public DocumentReview? Review { get; set; }

        [Required, MaxLength(450)] public string ProjectId { get; set; } = string.Empty;

        /// <summary>The document concerned; null for a missing piece.</summary>
        [MaxLength(450)] public string? DocumentId { get; set; }

        /// <summary>The version the finding is about (the reviewed one); null for a missing piece.</summary>
        public int? VersionNumber { get; set; }

        /// <summary>For a missing piece: the category the dossier lacks.</summary>
        public DocumentCategory? MissingCategory { get; set; }

        [Required, MaxLength(64)] public string Stage { get; set; } = string.Empty;

        /// <summary>One of <see cref="FindingKinds"/>.</summary>
        [Required, MaxLength(20)] public string Kind { get; set; } = string.Empty;

        /// <summary>One of <see cref="FindingCategories"/>.</summary>
        [Required, MaxLength(40)] public string Category { get; set; } = string.Empty;

        /// <summary>Free reference (article, clause, section, page). No decree citation is required (user decision 6).</summary>
        [MaxLength(200)] public string? Reference { get; set; }

        [Required, MaxLength(2000)] public string Text { get; set; } = string.Empty;

        [Required, MaxLength(450)] public string CreatedBy { get; set; } = string.Empty;
        [MaxLength(255)] public string? CreatedByName { get; set; }

        // The answer, written by the editor once the next version (or the missing piece) is in the dossier
        [MaxLength(2000)] public string? Response { get; set; }
        public int? RespondedWithVersion { get; set; }
        [MaxLength(450)] public string? RespondedBy { get; set; }
        public DateTime? RespondedAt { get; set; }
    }

    public static class ReviewDecisions
    {
        public const string Approved = "approved";
        public const string ApprovedWithReservations = "approved_with_reservations";
        public const string Rejected = "rejected";
        public static readonly string[] All = [Approved, ApprovedWithReservations, Rejected];
    }

    public static class FindingKinds
    {
        /// <summary>Why a version is « non conforme ».</summary>
        public const string Motif = "motif";
        /// <summary>A point to fix on a version « conforme avec réserves »; does not block moving forward.</summary>
        public const string Reserve = "reserve";
        /// <summary>A piece the dossier lacks.</summary>
        public const string Missing = "missing";
    }

    public static class FindingCategories
    {
        public const string Incomplete = "incomplete";
        public const string Regulatory = "regulatory";
        public const string Inconsistency = "inconsistency";
        public const string Clerical = "clerical";
        public const string Form = "form";
        public const string WrongPiece = "wrong_piece";
        public const string Other = "other";

        /// <summary>The labels shown to users. Mirrored in SIGAO-3 (step 5): change both together.</summary>
        public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
        {
            [Incomplete] = "Pièce incomplète",
            [Regulatory] = "Non-conformité réglementaire",
            [Inconsistency] = "Incohérence entre pièces",
            [Clerical] = "Erreur matérielle",
            [Form] = "Forme : non signée, illisible, mauvais format",
            [WrongPiece] = "Mauvaise pièce ou mauvaise version",
            [Other] = "Autre",
        };
    }
}
