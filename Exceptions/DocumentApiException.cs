using sigao.api.DTOs;

namespace sigao.api.Exceptions
{
    /// <summary>
    /// Base exception class for document API operations
    /// </summary>
    public class DocumentApiException : Exception
    {
        public string ErrorCode { get; }
        public int StatusCode { get; }
        public bool IsRetryable { get; }

        public DocumentApiException(
            string errorCode, 
            string message, 
            int statusCode = 500, 
            bool isRetryable = false, 
            Exception? innerException = null)
            : base(message, innerException)
        {
            ErrorCode = errorCode;
            StatusCode = statusCode;
            IsRetryable = isRetryable;
        }
    }

    /// <summary>
    /// Exception for document validation errors
    /// </summary>
    public class DocumentValidationException : DocumentApiException
    {
        public Dictionary<string, string[]>? ValidationErrors { get; }

        public DocumentValidationException(
            string message, 
            Dictionary<string, string[]>? validationErrors = null)
            : base(DocumentErrorCodes.ValidationError, message, 400)
        {
            ValidationErrors = validationErrors;
        }
    }

    /// <summary>
    /// Exception for document not found errors
    /// </summary>
    public class DocumentNotFoundException : DocumentApiException
    {
        public string? DocumentId { get; }

        public DocumentNotFoundException(string? documentId = null)
            : base(DocumentErrorCodes.DocumentNotFound, 
                   documentId != null 
                       ? $"Document with ID '{documentId}' was not found."
                       : "The requested document was not found.", 
                   404)
        {
            DocumentId = documentId;
        }
    }

    /// <summary>
    /// Exception for document permission errors
    /// </summary>
    public class DocumentPermissionException : DocumentApiException
    {
        public string? UserId { get; }
        public string? RequiredRole { get; }

        public DocumentPermissionException(
            string message, 
            string? userId = null, 
            string? requiredRole = null)
            : base(DocumentErrorCodes.PermissionError, message, 403)
        {
            UserId = userId;
            RequiredRole = requiredRole;
        }
    }

    /// <summary>
    /// Exception for workflow permission errors
    /// </summary>
    public class WorkflowPermissionException : DocumentApiException
    {
        public string? WorkflowStep { get; }
        public string? UserRole { get; }

        public WorkflowPermissionException(
            string message, 
            string? workflowStep = null, 
            string? userRole = null)
            : base(DocumentErrorCodes.WorkflowPermissionDenied, message, 403)
        {
            WorkflowStep = workflowStep;
            UserRole = userRole;
        }
    }

    /// <summary>
    /// Exception for document conflict errors (document in use, etc.)
    /// </summary>
    public class DocumentConflictException : DocumentApiException
    {
        public string? ConflictReason { get; }

        public DocumentConflictException(string message, string? conflictReason = null)
            : base(DocumentErrorCodes.DocumentInUse, message, 409)
        {
            ConflictReason = conflictReason;
        }
    }

    /// <summary>
    /// Exception for file-related errors
    /// </summary>
    public class FileOperationException : DocumentApiException
    {
        public string? FileName { get; }
        public long? FileSize { get; }

        public FileOperationException(
            string errorCode, 
            string message, 
            int statusCode, 
            string? fileName = null, 
            long? fileSize = null, 
            Exception? innerException = null)
            : base(errorCode, message, statusCode, false, innerException)
        {
            FileName = fileName;
            FileSize = fileSize;
        }

        public static FileOperationException FileTooLarge(string fileName, long fileSize, long maxSize)
        {
            return new FileOperationException(
                DocumentErrorCodes.FileTooLarge,
                $"File '{fileName}' ({fileSize:N0} bytes) exceeds the maximum allowed size of {maxSize:N0} bytes.",
                413,
                fileName,
                fileSize);
        }

        public static FileOperationException UnsupportedFileType(string fileName, string fileType)
        {
            return new FileOperationException(
                DocumentErrorCodes.UnsupportedFileType,
                $"File type '{fileType}' is not supported for file '{fileName}'.",
                415,
                fileName);
        }

        public static FileOperationException FileProcessingError(string fileName, Exception innerException)
        {
            return new FileOperationException(
                DocumentErrorCodes.FileProcessingError,
                $"An error occurred while processing file '{fileName}'.",
                422,
                fileName,
                innerException: innerException);
        }
    }

    /// <summary>
    /// Exception for bulk operation errors
    /// </summary>
    public class BulkOperationException : DocumentApiException
    {
        public int TotalItems { get; }
        public int SuccessfulItems { get; }
        public int FailedItems { get; }
        public List<BulkOperationError> Errors { get; }

        public BulkOperationException(
            int totalItems, 
            int successfulItems, 
            List<BulkOperationError> errors)
            : base(
                errors.Count == totalItems 
                    ? DocumentErrorCodes.BulkOperationError 
                    : DocumentErrorCodes.BulkOperationPartialFailure,
                $"Bulk operation completed with {errors.Count} errors out of {totalItems} items.",
                errors.Count == totalItems ? 400 : 207) // 207 Multi-Status for partial failures
        {
            TotalItems = totalItems;
            SuccessfulItems = successfulItems;
            FailedItems = errors.Count;
            Errors = errors;
        }
    }

    /// <summary>
    /// Individual error in a bulk operation
    /// </summary>
    public class BulkOperationError
    {
        public string ItemId { get; set; } = string.Empty;
        public string ErrorCode { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public int StatusCode { get; set; }
    }
}