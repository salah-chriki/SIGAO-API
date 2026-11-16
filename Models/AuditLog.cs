using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// Audit log entry for tracking document operations
    /// </summary>
    public class AuditLog
    {
        /// <summary>
        /// Unique identifier for the audit log entry
        /// </summary>
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Timestamp when the operation occurred
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// ID of the user who performed the operation
        /// </summary>
        [Required]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Email or username of the user
        /// </summary>
        public string? UserEmail { get; set; }

        /// <summary>
        /// Role of the user at the time of operation
        /// </summary>
        public string? UserRole { get; set; }

        /// <summary>
        /// Type of operation performed
        /// </summary>
        [Required]
        public string Operation { get; set; } = string.Empty;

        /// <summary>
        /// Resource type (Document, Project, User, etc.)
        /// </summary>
        [Required]
        public string ResourceType { get; set; } = string.Empty;

        /// <summary>
        /// ID of the resource that was operated on
        /// </summary>
        [Required]
        public string ResourceId { get; set; } = string.Empty;

        /// <summary>
        /// Name or title of the resource
        /// </summary>
        public string? ResourceName { get; set; }

        /// <summary>
        /// Result of the operation (Success, Failed, PartialSuccess)
        /// </summary>
        [Required]
        public string Result { get; set; } = string.Empty;

        /// <summary>
        /// HTTP status code of the operation
        /// </summary>
        public int? StatusCode { get; set; }

        /// <summary>
        /// Error message if operation failed
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Error code if operation failed
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// IP address of the client
        /// </summary>
        public string? ClientIpAddress { get; set; }

        /// <summary>
        /// User agent of the client
        /// </summary>
        public string? UserAgent { get; set; }

        /// <summary>
        /// Request ID for correlation
        /// </summary>
        public string? RequestId { get; set; }

        /// <summary>
        /// Session ID if available
        /// </summary>
        public string? SessionId { get; set; }

        /// <summary>
        /// Duration of the operation in milliseconds
        /// </summary>
        public long? DurationMs { get; set; }

        /// <summary>
        /// Additional metadata as JSON
        /// </summary>
        public string? Metadata { get; set; }

        /// <summary>
        /// Changes made (before/after values) as JSON
        /// </summary>
        public string? Changes { get; set; }

        /// <summary>
        /// Category of the audit event
        /// </summary>
        public string Category { get; set; } = "Document";

        /// <summary>
        /// Severity level of the audit event
        /// </summary>
        public string Severity { get; set; } = "Information";

        /// <summary>
        /// Whether this is a security-related event
        /// </summary>
        public bool IsSecurityEvent { get; set; }

        /// <summary>
        /// Whether this operation was successful
        /// </summary>
        public bool IsSuccess => Result == "Success";
    }

    /// <summary>
    /// Audit log operation types
    /// </summary>
    public static class AuditOperations
    {
        // Document operations
        public const string DocumentCreate = "Document.Create";
        public const string DocumentRead = "Document.Read";
        public const string DocumentUpdate = "Document.Update";
        public const string DocumentDelete = "Document.Delete";
        public const string DocumentDownload = "Document.Download";
        public const string DocumentUpload = "Document.Upload";
        public const string DocumentReplace = "Document.Replace";
        public const string DocumentReview = "Document.Review";
        public const string DossierArchive = "Dossier.Archive";
        public const string DossierLegalHold = "Dossier.LegalHold";
        public const string DocumentSearch = "Document.Search";
        public const string DocumentBulkDelete = "Document.BulkDelete";
        public const string DocumentBulkUpdate = "Document.BulkUpdate";

        // Permission operations
        public const string PermissionCheck = "Permission.Check";
        public const string PermissionDenied = "Permission.Denied";
        public const string WorkflowValidation = "Workflow.Validation";

        // Authentication operations
        public const string UserLogin = "User.Login";
        public const string UserLogout = "User.Logout";
        public const string UserLoginFailed = "User.LoginFailed";

        // System operations
        public const string SystemStartup = "System.Startup";
        public const string SystemShutdown = "System.Shutdown";
        public const string ConfigurationChange = "System.ConfigurationChange";
    }

    /// <summary>
    /// Audit log result types
    /// </summary>
    public static class AuditResults
    {
        public const string Success = "Success";
        public const string Failed = "Failed";
        public const string PartialSuccess = "PartialSuccess";
        public const string Unauthorized = "Unauthorized";
        public const string Forbidden = "Forbidden";
        public const string NotFound = "NotFound";
        public const string ValidationError = "ValidationError";
    }

    /// <summary>
    /// Audit log categories
    /// </summary>
    public static class AuditCategories
    {
        public const string Document = "Document";
        public const string Security = "Security";
        public const string Authentication = "Authentication";
        public const string Authorization = "Authorization";
        public const string System = "System";
        public const string Performance = "Performance";
        public const string Error = "Error";
    }

    /// <summary>
    /// Audit log severity levels
    /// </summary>
    public static class AuditSeverity
    {
        public const string Critical = "Critical";
        public const string High = "High";
        public const string Medium = "Medium";
        public const string Low = "Low";
        public const string Information = "Information";
    }
}
