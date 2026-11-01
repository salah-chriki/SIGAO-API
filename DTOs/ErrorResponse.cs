using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// Standardized error response model for API errors
    /// </summary>
    public class ErrorResponse
    {
        public string Message { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string? ErrorCode { get; set; }
        public Dictionary<string, string[]>? ValidationErrors { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string? TraceId { get; set; }
    }

    /// <summary>
    /// File validation error response with specific file error details
    /// </summary>
    public class FileValidationErrorResponse : ErrorResponse
    {
        public List<FileError> FileErrors { get; set; } = new();
    }

    /// <summary>
    /// Individual file error details
    /// </summary>
    public class FileError
    {
        public string FileName { get; set; } = string.Empty;
        public int FileIndex { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string ErrorType { get; set; } = string.Empty;
        public long? FileSize { get; set; }
        public string? ContentType { get; set; }
    }

    /// <summary>
    /// Transaction rollback error response
    /// </summary>
    public class TransactionErrorResponse : ErrorResponse
    {
        public string TransactionId { get; set; } = string.Empty;
        public List<string> RollbackActions { get; set; } = new();
        public string FailurePoint { get; set; } = string.Empty;
    }
}
