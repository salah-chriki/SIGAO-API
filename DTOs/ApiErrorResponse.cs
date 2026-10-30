namespace sigao.api.DTOs
{
    /// <summary>
    /// Standardized API error response format for document management operations
    /// </summary>
    public class ApiErrorResponse
    {
        /// <summary>
        /// Error information
        /// </summary>
        public ApiError Error { get; set; } = new ApiError();
    }

    /// <summary>
    /// Detailed error information
    /// </summary>
    public class ApiError
    {
        /// <summary>
        /// Error code for programmatic handling
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Human-readable error message
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Additional error details
        /// </summary>
        public ApiErrorDetails Details { get; set; } = new ApiErrorDetails();
    }

    /// <summary>
    /// Additional error context and details
    /// </summary>
    public class ApiErrorDetails
    {
        /// <summary>
        /// Error timestamp
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Request ID for tracing
        /// </summary>
        public string? RequestId { get; set; }

        /// <summary>
        /// Request path that caused the error
        /// </summary>
        public string? Path { get; set; }

        /// <summary>
        /// HTTP method used
        /// </summary>
        public string? Method { get; set; }

        /// <summary>
        /// Whether the error is retryable
        /// </summary>
        public bool IsRetryable { get; set; }

        /// <summary>
        /// Additional context information
        /// </summary>
        public Dictionary<string, object>? AdditionalInfo { get; set; }
    }

    /// <summary>
    /// Document-specific error codes for consistent error handling
    /// </summary>
    public static class DocumentErrorCodes
    {
        // Validation Errors (400)
        public const string ValidationError = "VALIDATION_ERROR";
        public const string InvalidInput = "INVALID_INPUT";
        public const string MissingRequiredField = "MISSING_REQUIRED_FIELD";
        public const string InvalidFileFormat = "INVALID_FILE_FORMAT";
        public const string InvalidDocumentCategory = "INVALID_DOCUMENT_CATEGORY";
        
        // Authentication Errors (401)
        public const string AuthError = "AUTH_ERROR";
        public const string InvalidToken = "INVALID_TOKEN";
        public const string TokenExpired = "TOKEN_EXPIRED";
        public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";
        
        // Authorization Errors (403)
        public const string PermissionError = "PERMISSION_ERROR";
        public const string InsufficientPermissions = "INSUFFICIENT_PERMISSIONS";
        public const string WorkflowPermissionDenied = "WORKFLOW_PERMISSION_DENIED";
        public const string RolePermissionDenied = "ROLE_PERMISSION_DENIED";
        
        // Document Ownership Errors (403)
        public const string DocumentOwnershipRequired = "DOCUMENT_OWNERSHIP_REQUIRED";
        public const string NotDocumentOwner = "NOT_DOCUMENT_OWNER";
        public const string OrphanedDocumentAccess = "ORPHANED_DOCUMENT_ACCESS";
        public const string OwnershipValidationFailed = "OWNERSHIP_VALIDATION_FAILED";
        
        // Not Found Errors (404)
        public const string DocumentNotFound = "DOCUMENT_NOT_FOUND";
        public const string ProjectNotFound = "PROJECT_NOT_FOUND";
        public const string UserNotFound = "USER_NOT_FOUND";
        public const string CategoryNotFound = "CATEGORY_NOT_FOUND";
        
        // Conflict Errors (409)
        public const string DocumentInUse = "DOCUMENT_IN_USE";
        public const string DocumentAlreadyExists = "DOCUMENT_ALREADY_EXISTS";
        public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
        
        // File Errors (413, 415, 422)
        public const string FileSizeError = "FILE_SIZE_ERROR";
        public const string FileTypeError = "FILE_TYPE_ERROR";
        public const string FileTooLarge = "FILE_TOO_LARGE";
        public const string UnsupportedFileType = "UNSUPPORTED_FILE_TYPE";
        public const string CorruptedFile = "CORRUPTED_FILE";
        public const string FileProcessingError = "FILE_PROCESSING_ERROR";
        
        // Timeout Errors (408)
        public const string TimeoutError = "TIMEOUT_ERROR";
        public const string UploadTimeout = "UPLOAD_TIMEOUT";
        public const string ProcessingTimeout = "PROCESSING_TIMEOUT";
        
        // Rate Limiting (429)
        public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
        public const string TooManyRequests = "TOO_MANY_REQUESTS";
        
        // Server Errors (500)
        public const string ServerError = "SERVER_ERROR";
        public const string DatabaseError = "DATABASE_ERROR";
        public const string FileSystemError = "FILE_SYSTEM_ERROR";
        public const string ConfigurationError = "CONFIGURATION_ERROR";
        
        // Service Errors (502, 503)
        public const string NetworkError = "NETWORK_ERROR";
        public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
        public const string ExternalServiceError = "EXTERNAL_SERVICE_ERROR";
        
        // Operation-Specific Errors
        public const string BulkOperationError = "BULK_OPERATION_ERROR";
        public const string BulkOperationPartialFailure = "BULK_OPERATION_PARTIAL_FAILURE";
        public const string SearchError = "SEARCH_ERROR";
        public const string SearchTimeout = "SEARCH_TIMEOUT";
        public const string ProgressTrackingError = "PROGRESS_TRACKING_ERROR";
        public const string WebSocketError = "WEBSOCKET_ERROR";
        
        // Workflow-Specific Errors
        public const string WorkflowError = "WORKFLOW_ERROR";
        public const string InvalidWorkflowState = "INVALID_WORKFLOW_STATE";
        public const string WorkflowStepNotFound = "WORKFLOW_STEP_NOT_FOUND";
        
        // Audit and Compliance Errors
        public const string AuditLogError = "AUDIT_LOG_ERROR";
        public const string ComplianceViolation = "COMPLIANCE_VIOLATION";
    }
}