using System.Security;
using System.Text.Json;
using sigao.api.DTOs;
using sigao.api.Exceptions;

namespace sigao.api.Middleware
{
    /// <summary>
    /// Middleware for handling exceptions in document management API operations
    /// Provides consistent error responses with proper HTTP status codes and error codes
    /// </summary>
    public class DocumentApiExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<DocumentApiExceptionMiddleware> _logger;
        private readonly IHostEnvironment _environment;
        private readonly JsonSerializerOptions _jsonOptions;

        public DocumentApiExceptionMiddleware(
            RequestDelegate next,
            ILogger<DocumentApiExceptionMiddleware> logger,
            IHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client went away (closed tab, navigation): not a server fault, nothing to answer
                _logger.LogInformation("Request {Method} {Path} aborted by the client",
                    context.Request.Method, context.Request.Path.Value);
            }
            catch (Exception exception)
            {
                var (statusCode, errorCode) = MapExceptionToError(exception);

                // A mapped client error (validation, not found, refused) is a warning without stack trace;
                // only a server-side failure is an error with the full exception. The correlation id is on
                // every event already (CorrelationIdMiddleware) and in the response as "requestId".
                if (statusCode >= 500)
                {
                    _logger.LogError(exception,
                        "Unhandled exception on {Method} {Path}: {StatusCode} {ErrorCode}",
                        context.Request.Method, context.Request.Path.Value, statusCode, errorCode);
                }
                else
                {
                    _logger.LogWarning(
                        "Request {Method} {Path} failed with {StatusCode} {ErrorCode}: {ExceptionType} {ExceptionMessage}",
                        context.Request.Method, context.Request.Path.Value, statusCode, errorCode,
                        exception.GetType().Name, exception.Message);
                }

                if (context.Response.HasStarted)
                {
                    // Headers are gone: a JSON body can no longer be written; abort so the client sees a failure
                    _logger.LogWarning("Response already started for {Path}; the connection is aborted", context.Request.Path.Value);
                    context.Abort();
                    return;
                }

                await HandleExceptionAsync(context, exception);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var errorResponse = CreateErrorResponse(exception, context);
            var (statusCode, _) = MapExceptionToError(exception);

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            var jsonResponse = JsonSerializer.Serialize(errorResponse, _jsonOptions);
            await context.Response.WriteAsync(jsonResponse);
        }

        private ApiErrorResponse CreateErrorResponse(Exception exception, HttpContext context)
        {
            var (statusCode, errorCode) = MapExceptionToError(exception);
            var isRetryable = IsRetryableError(exception, statusCode);

            return new ApiErrorResponse
            {
                Error = new ApiError
                {
                    Code = errorCode,
                    Message = GetUserFriendlyMessage(errorCode),
                    Details = new ApiErrorDetails
                    {
                        Timestamp = DateTime.UtcNow,
                        RequestId = context.TraceIdentifier,
                        Path = context.Request.Path,
                        Method = context.Request.Method,
                        IsRetryable = isRetryable,
                        AdditionalInfo = GetAdditionalErrorInfo(exception)
                    }
                }
            };
        }

        private static (int statusCode, string errorCode) MapExceptionToError(Exception exception)
        {
            return exception switch
            {
                // Custom document API exceptions
                DocumentApiException docEx => (docEx.StatusCode, docEx.ErrorCode),

                // A write lost a race with another one (optimistic concurrency): nothing was saved, the client reloads
                StaleDossierException => (409, StaleDossierException.Code),
                Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException => (409, DocumentErrorCodes.ConcurrencyConflict),
                // The database refused a write (constraint) or did not answer (outage, timeout, deadlock victim).
                // Neither is the caller's input being invalid: before these lines an unreachable SQL Server was
                // answered as a generic 500, indistinguishable from a bug in the API.
                Microsoft.EntityFrameworkCore.DbUpdateException => (500, DocumentErrorCodes.DatabaseError),
                Microsoft.Data.SqlClient.SqlException => (503, DocumentErrorCodes.ServiceUnavailable),
                InvalidOperationException { InnerException: Microsoft.Data.SqlClient.SqlException } => (503, DocumentErrorCodes.ServiceUnavailable),

                // Standard .NET exceptions
                ArgumentNullException => (400, DocumentErrorCodes.ValidationError),
                ArgumentException => (400, DocumentErrorCodes.ValidationError),
                InvalidOperationException => (400, DocumentErrorCodes.ValidationError),
                UnauthorizedAccessException => (401, DocumentErrorCodes.AuthError),
                SecurityException => (403, DocumentErrorCodes.PermissionError),
                FileNotFoundException => (404, DocumentErrorCodes.DocumentNotFound),
                DirectoryNotFoundException => (404, DocumentErrorCodes.DocumentNotFound),
                InvalidDataException => (400, DocumentErrorCodes.FileTypeError),
                IOException when exception.Message.Contains("size") => (413, DocumentErrorCodes.FileSizeError),
                IOException => (500, DocumentErrorCodes.ServerError),
                TimeoutException => (408, DocumentErrorCodes.TimeoutError),
                TaskCanceledException => (408, DocumentErrorCodes.TimeoutError),
                OperationCanceledException => (408, DocumentErrorCodes.TimeoutError),
                HttpRequestException => (502, DocumentErrorCodes.NetworkError),
                EmailDeliveryException => (503, DocumentErrorCodes.ServiceUnavailable),
                NotSupportedException => (501, DocumentErrorCodes.ServerError),
                OutOfMemoryException => (503, DocumentErrorCodes.ServiceUnavailable),
                _ => (500, DocumentErrorCodes.ServerError)
            };
        }

        private static string GetUserFriendlyMessage(string errorCode)
        {
            return errorCode switch
            {
                DocumentErrorCodes.ValidationError => "The request contains invalid data. Please check your input and try again.",
                DocumentErrorCodes.AuthError => "Authentication is required to access this resource.",
                DocumentErrorCodes.PermissionError => "You don't have permission to perform this operation.",
                DocumentErrorCodes.DocumentNotFound => "The requested document could not be found.",
                DocumentErrorCodes.DocumentInUse => "The document cannot be modified because it's currently in use.",
                DocumentErrorCodes.FileSizeError => "The file size exceeds the maximum allowed limit.",
                DocumentErrorCodes.FileTypeError => "The file type is not supported or invalid.",
                DocumentErrorCodes.NetworkError => "A network error occurred. Please try again later.",
                DocumentErrorCodes.TimeoutError => "The operation timed out. Please try again.",
                DocumentErrorCodes.ServiceUnavailable => "The service is temporarily unavailable. Please try again later.",
                DocumentErrorCodes.ServerError => "An internal server error occurred. Please contact support if the problem persists.",
                DocumentErrorCodes.DatabaseError => "The change could not be saved. Please try again or contact support if the problem persists.",
                DocumentErrorCodes.ConcurrencyConflict or StaleDossierException.Code => "Cet élément a été modifié entre-temps par un autre utilisateur. Rechargez la page puis réessayez.",
                _ => "An unexpected error occurred. Please try again or contact support."
            };
        }

        private static bool IsRetryableError(Exception exception, int statusCode)
        {
            return exception switch
            {
                TimeoutException => true,
                TaskCanceledException => true,
                OperationCanceledException => true,
                HttpRequestException => true,
                IOException when statusCode >= 500 => true,
                _ when statusCode >= 500 => true,
                _ when statusCode == 408 => true, // Request Timeout
                _ when statusCode == 429 => true, // Too Many Requests
                _ when statusCode == 502 => true, // Bad Gateway
                _ when statusCode == 503 => true, // Service Unavailable
                _ when statusCode == 504 => true, // Gateway Timeout
                _ => false
            };
        }

        private Dictionary<string, object>? GetAdditionalErrorInfo(Exception exception)
        {
            var info = new Dictionary<string, object>();

            // Exception type for debugging, in development only: elsewhere it tells an attacker about the internals.
            // The log has it, under the response's requestId.
            if (_environment.IsDevelopment())
                info["exceptionType"] = exception.GetType().Name;

            // Add specific information based on exception type
            switch (exception)
            {
                case DocumentValidationException validationEx when validationEx.ValidationErrors != null:
                    info["validationErrors"] = validationEx.ValidationErrors;
                    break;

                case DocumentNotFoundException notFoundEx when !string.IsNullOrEmpty(notFoundEx.DocumentId):
                    info["documentId"] = notFoundEx.DocumentId;
                    break;

                case DocumentPermissionException permEx:
                    if (!string.IsNullOrEmpty(permEx.UserId))
                        info["userId"] = permEx.UserId;
                    if (!string.IsNullOrEmpty(permEx.RequiredRole))
                        info["requiredRole"] = permEx.RequiredRole;
                    break;

                case WorkflowPermissionException workflowEx:
                    if (!string.IsNullOrEmpty(workflowEx.WorkflowStep))
                        info["workflowStep"] = workflowEx.WorkflowStep;
                    if (!string.IsNullOrEmpty(workflowEx.UserRole))
                        info["userRole"] = workflowEx.UserRole;
                    break;

                case DocumentConflictException conflictEx when !string.IsNullOrEmpty(conflictEx.ConflictReason):
                    info["conflictReason"] = conflictEx.ConflictReason;
                    break;

                case FileOperationException fileEx:
                    if (!string.IsNullOrEmpty(fileEx.FileName))
                        info["fileName"] = Path.GetFileName(fileEx.FileName);
                    if (fileEx.FileSize.HasValue)
                        info["fileSize"] = fileEx.FileSize.Value;
                    break;

                case BulkOperationException bulkEx:
                    info["totalItems"] = bulkEx.TotalItems;
                    info["successfulItems"] = bulkEx.SuccessfulItems;
                    info["failedItems"] = bulkEx.FailedItems;
                    info["errors"] = bulkEx.Errors;
                    break;

                case ArgumentException argEx when !string.IsNullOrEmpty(argEx.ParamName):
                    info["parameterName"] = argEx.ParamName;
                    break;

                case FileNotFoundException fileEx when !string.IsNullOrEmpty(fileEx.FileName):
                    info["fileName"] = Path.GetFileName(fileEx.FileName); // Only filename, not full path
                    break;

                case IOException:
                    info["ioErrorType"] = "file_operation";
                    break;

                case HttpRequestException:
                    info["networkErrorType"] = "http_request";
                    break;
            }

            return info.Count > 0 ? info : null;
        }
    }
}
