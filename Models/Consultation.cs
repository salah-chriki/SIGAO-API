using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// One contribution to the user consultation held before SIGAO goes into production (« Consultation SIGAO »):
    /// the participant's profile, their answers to the questionnaire (Consultation/Questionnaire.cs) and the points they
    /// reported. Feedback only: nothing in the workflow, the alerts or the reports reads these tables.
    /// </summary>
    public class FeedbackSubmission
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>Sequence number (identity) behind the reference shown to people: CONS-{year}-{Number:0000}.</summary>
        public int Number { get; set; }

        /// <summary>Chosen by the browser when the questionnaire opens: sending the same key twice saves one submission.</summary>
        public string SubmissionKey { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;

        // The author as they were when they answered (an account can be renamed, moved or deleted later)
        public string UserName { get; set; } = string.Empty;
        public string? UserEmail { get; set; }
        public string? UserRole { get; set; }
        public string? DirectionName { get; set; }

        public string Service { get; set; } = string.Empty;
        public string? ServiceOther { get; set; }
        public string Function { get; set; } = string.Empty;
        public bool MayContact { get; set; }
        public string? FinalComment { get; set; }

        public int QuestionnaireVersion { get; set; }
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public ICollection<FeedbackAnswer> Answers { get; set; } = [];
        public ICollection<FeedbackItem> Items { get; set; } = [];

        public string Reference => ConsultationReferences.Of(SubmittedAt, Number);
    }

    /// <summary>One answer to a closed or short question; several choices are stored as a JSON array.</summary>
    public class FeedbackAnswer
    {
        public int Id { get; set; }
        public string SubmissionId { get; set; } = string.Empty;
        public FeedbackSubmission? Submission { get; set; }
        public string QuestionKey { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>
    /// A point a participant reported (situation, expectation, stage, impact, priority) and its review. The review never
    /// changes what the participant wrote: the reviewer's theme, stage and priority sit beside theirs.
    /// </summary>
    public class FeedbackItem
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string SubmissionId { get; set; } = string.Empty;
        public FeedbackSubmission? Submission { get; set; }

        /// <summary>1, 2, 3… within the submission: the point's reference is the submission's plus "-{Position}".</summary>
        public int Position { get; set; }

        public string Step { get; set; } = string.Empty;
        public string Theme { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string CurrentSituation { get; set; } = string.Empty;
        public string ExpectedBehaviour { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string Impact { get; set; } = string.Empty;
        public string? ImpactDetail { get; set; }
        public string? Example { get; set; }
        public string Priority { get; set; } = string.Empty;

        public string Status { get; set; } = FeedbackStatuses.New;
        public string? ReviewPriority { get; set; }
        public string? ReviewTheme { get; set; }
        public string? ReviewStage { get; set; }
        public string? DuplicateOfId { get; set; }
        public string? ReviewNote { get; set; }
        public string? PublicNote { get; set; }
        public string? RequirementRef { get; set; }
        public string? ReviewedById { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = [];

        public ICollection<FeedbackAttachment> Attachments { get; set; } = [];
    }

    /// <summary>A screenshot or PDF joined to a point, stored in its own folder (FileStorage, "consultation").</summary>
    public class FeedbackAttachment
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string ItemId { get; set; } = string.Empty;
        public FeedbackItem? Item { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StoredPath { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }

    public static class FeedbackStatuses
    {
        public const string New = "NOUVEAU";
        public const string InAnalysis = "EN_ANALYSE";
        public const string Accepted = "RETENU";
        public const string OutOfScope = "HORS_PERIMETRE";
        public const string Duplicate = "DOUBLON";
        public const string Done = "TRAITE";

        public static readonly IReadOnlyList<string> All = [New, InAnalysis, Accepted, OutOfScope, Duplicate, Done];
    }

    public static class ConsultationReferences
    {
        public static string Of(DateTime submittedAt, int number) => $"CONS-{submittedAt.Year}-{number:D4}";
    }

    /// <summary>Journal operations of the consultation (AuditLogs, category Consultation).</summary>
    public static class ConsultationAuditOperations
    {
        public const string Category = "Consultation";
        public const string Submit = "Consultation.Submit";
        public const string Review = "Consultation.Review";
        public const string Export = "Consultation.Export";
        public const string AttachmentDownload = "Consultation.AttachmentDownload";
        public const string Delete = "Consultation.Delete";
    }
}
