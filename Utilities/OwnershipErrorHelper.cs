using sigao.api.DTOs;
using sigao.api.Exceptions;
using sigao.api.Logging;

namespace sigao.api.Utilities
{
    /// <summary>
    /// Helper class for creating standardized ownership validation error responses
    /// </summary>
    public static class OwnershipErrorHelper
    {
        /// <summary>
        /// Creates a standardized API error response for document ownership exceptions
        /// </summary>
        /// <param name="ex">The document ownership exception</param>
        /// <param name="httpContext">The HTTP context for request details</param>
        /// <returns>Standardized API error response</returns>
        public static ApiErrorResponse CreateOwnershipErrorResponse(DocumentOwnershipException ex, HttpContext httpContext)
        {
            return new ApiErrorResponse
            {
                Error = new ApiError
                {
                    Code = ex.ErrorCode,
                    Message = ex.Message,
                    Details = new ApiErrorDetails
                    {
                        Timestamp = DateTime.UtcNow,
                        RequestId = httpContext.TraceIdentifier,
                        Path = httpContext.Request.Path,
                        Method = httpContext.Request.Method,
                        IsRetryable = false,
                        AdditionalInfo = new Dictionary<string, object>
                        {
                            { "documentId", ex.DocumentId },
                            { "operation", ex.Operation },
                            { "userId", ex.UserId }
                        }
                    }
                }
            };
        }

        /// <summary>
        /// Gets the appropriate HTTP status code for a document ownership error
        /// </summary>
        /// <param name="errorCode">The error code from the exception</param>
        /// <returns>HTTP status code</returns>
        public static int GetStatusCodeForOwnershipError(string errorCode)
        {
            return errorCode switch
            {
                DocumentErrorCodes.DocumentNotFound => 404,
                DocumentErrorCodes.ValidationError => 400,
                DocumentErrorCodes.AuthError => 401,
                _ => 403 // Default to Forbidden for ownership-related errors
            };
        }

        /// <summary>
        /// Logs ownership validation failure with security context
        /// </summary>
        /// <param name="logger">The logger instance</param>
        /// <param name="ex">The document ownership exception</param>
        /// <param name="httpContext">The HTTP context for request details</param>
        public static void LogOwnershipViolation(Microsoft.Extensions.Logging.ILogger logger, DocumentOwnershipException ex, HttpContext httpContext)
        {
            logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.OwnershipViolation,
                "Document ownership validation failed: user {UserId} attempted {Operation} on document {DocumentId} " +
                "from IP {ClientIp} with User-Agent {UserAgent}. Error: {ErrorCode} - {ErrorMessage}",
                ex.UserId,
                ex.Operation,
                ex.DocumentId,
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
                httpContext.Request.Headers.UserAgent.ToString(),
                ex.ErrorCode,
                ex.Message);
        }
    }
}
