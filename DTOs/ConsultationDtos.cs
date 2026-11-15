using sigao.api.Consultation;

namespace sigao.api.DTOs
{
    /// <summary>The JSON part ("payload") of POST /api/consultation/submissions; files come as "item-{index}" parts.</summary>
    public class ConsultationSubmissionRequest
    {
        public string? SubmissionKey { get; set; }
        public Dictionary<string, List<string>?>? Answers { get; set; }
        public List<ConsultationItemInput>? Items { get; set; }
    }

    public class ConsultationSubmittedDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public int ItemCount { get; set; }
        public int AttachmentCount { get; set; }
        /// <summary>True when this key had already been sent: nothing new was saved.</summary>
        public bool AlreadyReceived { get; set; }
    }

    public class QuestionnaireDto
    {
        public int Version { get; set; }
        public bool Open { get; set; }
        public DateTime? ClosesAt { get; set; }
        public string DefaultService { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? DirectionName { get; set; }
        public bool CanReview { get; set; }
        public IReadOnlyList<QuestionnaireStep> Steps { get; set; } = [];
        public IReadOnlyList<Question> Questions { get; set; } = [];
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ServiceStages { get; set; } = new Dictionary<string, IReadOnlyList<string>>();
        public IReadOnlyList<QuestionOption> Themes { get; set; } = [];
        public IReadOnlyList<QuestionOption> Stages { get; set; } = [];
        public IReadOnlyList<QuestionOption> Impacts { get; set; } = [];
        public IReadOnlyList<QuestionOption> Priorities { get; set; } = [];
        public IReadOnlyList<QuestionOption> Statuses { get; set; } = [];
        public IReadOnlyList<QuestionOption> Services { get; set; } = [];
        public ConsultationLimitsDto Limits { get; set; } = new();
    }

    public class ConsultationLimitsDto
    {
        public int MaxItems { get; set; } = Questionnaire.MaxItems;
        public int MaxAttachmentsPerItem { get; set; } = Questionnaire.MaxAttachmentsPerItem;
        public long MaxAttachmentBytes { get; set; } = Questionnaire.MaxAttachmentBytes;
        public long MaxRequestAttachmentBytes { get; set; } = Questionnaire.MaxRequestAttachmentBytes;
        public IReadOnlyList<string> AttachmentExtensions { get; set; } = Questionnaire.AttachmentExtensions;
        public int TitleLength { get; set; } = Questionnaire.ItemLimits.Title;
        public int SituationLength { get; set; } = Questionnaire.ItemLimits.CurrentSituation;
        public int ExpectedLength { get; set; } = Questionnaire.ItemLimits.ExpectedBehaviour;
        public int ImpactDetailLength { get; set; } = Questionnaire.ItemLimits.ImpactDetail;
        public int ExampleLength { get; set; } = Questionnaire.ItemLimits.Example;
    }

    /// <summary>A participant's own contribution: their points and what became of them (public part only).</summary>
    public class MySubmissionDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public List<MyItemDto> Items { get; set; } = [];
    }

    public class MyItemDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Theme { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? PublicNote { get; set; }
        public List<FeedbackAttachmentDto> Attachments { get; set; } = [];
    }

    public class FeedbackAttachmentDto
    {
        public string Id { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
    }

    public class FeedbackItemQuery
    {
        public string? Service { get; set; }
        public string? Theme { get; set; }
        public string? Stage { get; set; }
        public string? Priority { get; set; }
        public string? ReviewPriority { get; set; }
        public string? Status { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string? Search { get; set; }
        public string? Sort { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }

    /// <summary>A point as reviewers see it in the list, the detail panel and the export.</summary>
    public class FeedbackItemDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string SubmissionId { get; set; } = string.Empty;
        public string SubmissionReference { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorEmail { get; set; }
        public string Service { get; set; } = string.Empty;
        public string? ServiceOther { get; set; }
        public string Function { get; set; } = string.Empty;
        public string? DirectionName { get; set; }
        public bool MayContact { get; set; }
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
        public string Status { get; set; } = string.Empty;
        public string? ReviewPriority { get; set; }
        public string? ReviewTheme { get; set; }
        public string? ReviewStage { get; set; }
        public string? DuplicateOfId { get; set; }
        public string? DuplicateOfReference { get; set; }
        public string? ReviewNote { get; set; }
        public string? PublicNote { get; set; }
        public string? RequirementRef { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string RowVersion { get; set; } = string.Empty;
        public List<FeedbackAttachmentDto> Attachments { get; set; } = [];
    }

    public class FeedbackReviewRequest
    {
        public string? Status { get; set; }
        public string? ReviewPriority { get; set; }
        public string? ReviewTheme { get; set; }
        public string? ReviewStage { get; set; }
        public string? DuplicateOfId { get; set; }
        public string? ReviewNote { get; set; }
        public string? PublicNote { get; set; }
        public string? RequirementRef { get; set; }
        public string? RowVersion { get; set; }
    }

    public class FeedbackSubmissionDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorEmail { get; set; }
        public string? AuthorRole { get; set; }
        public string? DirectionName { get; set; }
        public string Service { get; set; } = string.Empty;
        public string? ServiceOther { get; set; }
        public string Function { get; set; } = string.Empty;
        public bool MayContact { get; set; }
        public string? FinalComment { get; set; }
        public int QuestionnaireVersion { get; set; }
        public Dictionary<string, List<string>> Answers { get; set; } = [];
        public List<FeedbackItemDto> Items { get; set; } = [];
    }

    public class FeedbackSummaryDto
    {
        public int Submissions { get; set; }
        public int Participants { get; set; }
        public int Items { get; set; }
        public int Blocking { get; set; }
        public Dictionary<string, int> ByStatus { get; set; } = [];
        public Dictionary<string, int> ByService { get; set; } = [];
    }

    /// <summary>The export: one row per point (filtered), and the closed answers of the submissions they come from.</summary>
    public class FeedbackExportDto
    {
        public List<FeedbackItemDto> Items { get; set; } = [];
        public List<FeedbackSubmissionDto> Submissions { get; set; } = [];
        public bool Truncated { get; set; }
    }

    /// <summary>« Règles à confirmer »: the answers to each rule question, by service.</summary>
    public class RuleQuestionResultDto
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int Respondents { get; set; }
        /// <summary>option value → service → count (choices).</summary>
        public Dictionary<string, Dictionary<string, int>> Counts { get; set; } = [];
        /// <summary>service → numbers given (number questions).</summary>
        public Dictionary<string, List<int>> Numbers { get; set; } = [];
        /// <summary>Details and references written beside the answer.</summary>
        public List<RuleTextDto> Texts { get; set; } = [];
    }

    public class RuleTextDto
    {
        public string Service { get; set; } = string.Empty;
        public string SubmissionReference { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
