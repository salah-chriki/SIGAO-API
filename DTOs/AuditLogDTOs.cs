using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Audit log entry for creating new audit records
    /// </summary>
    public class AuditLogEntry
    {
        /// <summary>
        /// Timestamp when the operation occurred
        /// </summary>
        public DateTime? Timestamp { get; set; }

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
        /// Duration of the operation in milliseconds
        /// </summary>
        public long? DurationMs { get; set; }

        /// <summary>
        /// Additional metadata
        /// </summary>
        public Dictionary<string, object>? Metadata { get; set; }

        /// <summary>
        /// Changes made (before/after values)
        /// </summary>
        public Dictionary<string, object>? Changes { get; set; }

        /// <summary>
        /// Category of the audit event
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// Severity level of the audit event
        /// </summary>
        public string? Severity { get; set; }

        /// <summary>
        /// Whether this is a security-related event
        /// </summary>
        public bool IsSecurityEvent { get; set; } = false;
    }

    /// <summary>
    /// Audit log DTO for API responses
    /// </summary>
    public class AuditLogDto
    {
        /// <summary>
        /// Unique identifier for the audit log entry
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Timestamp when the operation occurred
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// ID of the user who performed the operation
        /// </summary>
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
        public string Operation { get; set; } = string.Empty;

        /// <summary>
        /// Resource type (Document, Project, User, etc.)
        /// </summary>
        public string ResourceType { get; set; } = string.Empty;

        /// <summary>
        /// ID of the resource that was operated on
        /// </summary>
        public string ResourceId { get; set; } = string.Empty;

        /// <summary>
        /// Name or title of the resource
        /// </summary>
        public string? ResourceName { get; set; }

        /// <summary>
        /// Result of the operation (Success, Failed, PartialSuccess)
        /// </summary>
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
        /// Duration of the operation in milliseconds
        /// </summary>
        public long? DurationMs { get; set; }

        /// <summary>
        /// Additional metadata
        /// </summary>
        public Dictionary<string, object>? Metadata { get; set; }

        /// <summary>
        /// Changes made (before/after values)
        /// </summary>
        public Dictionary<string, object>? Changes { get; set; }

        /// <summary>
        /// Category of the audit event
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Severity level of the audit event
        /// </summary>
        public string Severity { get; set; } = string.Empty;

        /// <summary>
        /// Whether this is a security-related event
        /// </summary>
        public bool IsSecurityEvent { get; set; }
    }

    /// <summary>
    /// Query parameters for audit log search
    /// </summary>
    public class AuditLogQuery
    {
        /// <summary>
        /// Filter by user ID
        /// </summary>
        public string? UserId { get; set; }

        /// <summary>
        /// Filter by operation type
        /// </summary>
        public string? Operation { get; set; }

        /// <summary>
        /// Filter by resource type
        /// </summary>
        public string? ResourceType { get; set; }

        /// <summary>
        /// Filter by resource ID
        /// </summary>
        public string? ResourceId { get; set; }

        /// <summary>
        /// Filter by start date
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Filter by end date
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Filter by operation result
        /// </summary>
        public string? Result { get; set; }

        /// <summary>
        /// Filter by category
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// Filter by security events only
        /// </summary>
        public bool? IsSecurityEvent { get; set; }

        /// <summary>
        /// Number of results to return (default: 50, max: 1000)
        /// </summary>
        [Range(1, 1000, ErrorMessage = "Limit must be between 1 and 1000")]
        public int Limit { get; set; } = 50;

        /// <summary>
        /// Number of results to skip for pagination
        /// </summary>
        [Range(0, int.MaxValue, ErrorMessage = "Offset must be non-negative")]
        public int Offset { get; set; } = 0;

        /// <summary>
        /// Field to sort by (timestamp, operation, user, result)
        /// </summary>
        public string SortBy { get; set; } = "timestamp";

        /// <summary>
        /// Sort order (asc, desc)
        /// </summary>
        public string SortOrder { get; set; } = "desc";
    }

    /// <summary>
    /// Result of audit log query
    /// </summary>
    public class AuditLogQueryResult
    {
        /// <summary>
        /// Audit log entries
        /// </summary>
        public IEnumerable<AuditLogDto> AuditLogs { get; set; } = new List<AuditLogDto>();

        /// <summary>
        /// Total number of audit logs matching the query
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Number of results skipped
        /// </summary>
        public int Offset { get; set; }

        /// <summary>
        /// Number of results returned
        /// </summary>
        public int Limit { get; set; }
    }
}
