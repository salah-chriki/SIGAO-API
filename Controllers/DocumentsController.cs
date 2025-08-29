using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Mappers;

namespace sigao.api.Controllers
{
    /// <summary>
    /// Controller for document management operations including download, update, and delete
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentManagementService _documentManagementService;
        private readonly IBulkOperationService _bulkOperationService;
        private readonly IDocumentSearchService _documentSearchService;
        private readonly IDocumentRepository _documentRepository;
        private readonly IDocumentService _documentService;
        private readonly ILogger<DocumentsController> _logger;

        public DocumentsController(
            IDocumentManagementService documentManagementService,
            IBulkOperationService bulkOperationService,
            IDocumentSearchService documentSearchService,
            IDocumentRepository documentRepository,
            IDocumentService documentService,
            ILogger<DocumentsController> logger)
        {
            _documentManagementService = documentManagementService;
            _bulkOperationService = bulkOperationService;
            _documentSearchService = documentSearchService;
            _documentRepository = documentRepository;
            _documentService = documentService;
            _logger = logger;
        }

        /// <summary>
        /// Downloads a document with proper authentication and authorization
        /// </summary>
        /// <param name="documentId">The ID of the document to download</param>
        /// <returns>File stream with appropriate headers or error response</returns>
        [HttpGet("{documentId}/download")]
        public async Task<IActionResult> DownloadDocument(string documentId)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Download attempt without valid user ID for document {DocumentId}", documentId);
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                _logger.LogInformation("User {UserId} attempting to download document {DocumentId}", currentUserId, documentId);

                var result = await _documentManagementService.GetDocumentForDownloadAsync(documentId, currentUserId);

                if (!result.Success)
                {
                    _logger.LogWarning("Download failed for document {DocumentId} by user {UserId}: {ErrorMessage}", 
                        documentId, currentUserId, result.ErrorMessage);

                    return result.ErrorCode switch
                    {
                        "DOCUMENT_NOT_FOUND" => NotFound(new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        "PERMISSION_DENIED" => Forbid(),
                        _ => StatusCode(500, new { error = new { code = result.ErrorCode, message = result.ErrorMessage } })
                    };
                }

                _logger.LogInformation("Successfully serving download for document {DocumentId} to user {UserId}", 
                    documentId, currentUserId);

                // Set appropriate headers for file download
                var response = File(result.FileStream!, result.ContentType!, result.FileName);
                
                // Add caching headers
                if (!string.IsNullOrEmpty(result.ETag))
                {
                    Response.Headers["ETag"] = result.ETag;
                }
                
                if (result.LastModified.HasValue)
                {
                    Response.Headers["Last-Modified"] = result.LastModified.Value.ToString("R");
                }

                // Add security headers
                Response.Headers["X-Content-Type-Options"] = "nosniff";
                Response.Headers["Content-Length"] = result.FileSize.ToString();

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading document {DocumentId}", documentId);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Deletes a document with permission validation
        /// </summary>
        /// <param name="documentId">The ID of the document to delete</param>
        /// <returns>Deletion result or error response</returns>
        [HttpDelete("{documentId}")]
        public async Task<IActionResult> DeleteDocument(string documentId)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Delete attempt without valid user ID for document {DocumentId}", documentId);
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                _logger.LogInformation("User {UserId} attempting to delete document {DocumentId}", currentUserId, documentId);

                var result = await _documentManagementService.DeleteDocumentAsync(documentId, currentUserId);

                if (!result.Success)
                {
                    _logger.LogWarning("Delete failed for document {DocumentId} by user {UserId}: {ErrorMessage}", 
                        documentId, currentUserId, result.ErrorMessage);

                    return result.ErrorCode switch
                    {
                        "DOCUMENT_NOT_FOUND" => NotFound(new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        "PERMISSION_DENIED" => Forbid(),
                        "DOCUMENT_IN_USE" => Conflict(new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        _ => StatusCode(500, new { error = new { code = result.ErrorCode, message = result.ErrorMessage } })
                    };
                }

                _logger.LogInformation("Successfully deleted document {DocumentId} by user {UserId}", documentId, currentUserId);

                return Ok(new
                {
                    success = true,
                    documentId = result.DocumentId,
                    documentName = result.DocumentName,
                    deletionTimestamp = result.DeletionTimestamp,
                    message = "Document deleted successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document {DocumentId}", documentId);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Updates document metadata with validation
        /// </summary>
        /// <param name="documentId">The ID of the document to update</param>
        /// <param name="request">The update request containing new metadata</param>
        /// <returns>Updated document or error response</returns>
        [HttpPatch("{documentId}")]
        public async Task<IActionResult> UpdateDocumentMetadata(string documentId, [FromBody] UpdateDocumentRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Update attempt without valid user ID for document {DocumentId}", documentId);
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for document {DocumentId} update by user {UserId}", documentId, currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Invalid request data", details = ModelState } });
                }

                // Check if request has any updates
                if (request.Name == null && request.Category == null && request.Description == null)
                {
                    _logger.LogWarning("Empty update request for document {DocumentId} by user {UserId}", documentId, currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "At least one field must be provided for update" } });
                }

                _logger.LogInformation("User {UserId} attempting to update document {DocumentId}", currentUserId, documentId);

                var updatedDocument = await _documentManagementService.UpdateDocumentMetadataAsync(documentId, request, currentUserId);

                _logger.LogInformation("Successfully updated document {DocumentId} by user {UserId}", documentId, currentUserId);

                return Ok(new
                {
                    success = true,
                    document = updatedDocument,
                    message = "Document updated successfully"
                });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Document {DocumentId} not found for update by user {UserId}: {Message}", 
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return NotFound(new { error = new { code = "DOCUMENT_NOT_FOUND", message = ex.Message } });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning("Permission denied for document {DocumentId} update by user {UserId}: {Message}", 
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Validation error updating document {DocumentId} by user {UserId}: {Message}", 
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document {DocumentId}", documentId);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Searches documents with filtering, pagination, and sorting
        /// </summary>
        /// <param name="request">Search request with filters and pagination parameters</param>
        /// <returns>Search results with documents and pagination info</returns>
        [HttpGet]
        public async Task<IActionResult> SearchDocuments([FromQuery] DocumentSearchRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Search attempt without valid user ID");
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for document search by user {UserId}", currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Invalid search parameters", details = ModelState } });
                }

                _logger.LogInformation("User {UserId} searching documents with filters: Search={Search}, Category={Category}, ProjectId={ProjectId}, Limit={Limit}, Offset={Offset}", 
                    currentUserId, request.Search, request.Category, request.ProjectId, request.Limit, request.Offset);

                var result = await _documentSearchService.SearchDocumentsAsync(request, currentUserId);

                _logger.LogInformation("Document search completed for user {UserId}. Found {TotalCount} documents, returning {DocumentCount} results", 
                    currentUserId, result.Pagination.TotalCount, result.Documents.Count());

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = $"Found {result.Pagination.TotalCount} documents"
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Invalid search parameters by user {UserId}: {Message}", 
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching documents for user {UserId}", User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Performs bulk operations on multiple documents
        /// </summary>
        /// <param name="request">Bulk operation request with operation type and document IDs</param>
        /// <returns>Bulk operation results with success/failure details for each document</returns>
        [HttpPost("bulk")]
        public async Task<IActionResult> BulkOperations([FromBody] BulkOperationRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Bulk operation attempt without valid user ID");
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for bulk operation by user {UserId}", currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Invalid bulk operation request", details = ModelState } });
                }

                // Additional validation using the service
                var (isValid, validationErrors) = await _bulkOperationService.ValidateBulkOperationRequestAsync(request);
                if (!isValid)
                {
                    _logger.LogWarning("Bulk operation validation failed for user {UserId}: {Errors}", 
                        currentUserId, string.Join(", ", validationErrors));
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Bulk operation validation failed", details = validationErrors } });
                }

                // Check batch size limits
                var maxBatchSize = _bulkOperationService.GetMaxBatchSize();
                if (request.DocumentIds.Count() > maxBatchSize)
                {
                    _logger.LogWarning("Bulk operation exceeds max batch size for user {UserId}: {Count} > {MaxSize}", 
                        currentUserId, request.DocumentIds.Count(), maxBatchSize);
                    return BadRequest(new { error = new { code = "BATCH_SIZE_EXCEEDED", message = $"Maximum batch size is {maxBatchSize} documents" } });
                }

                _logger.LogInformation("User {UserId} performing bulk {Operation} on {Count} documents", 
                    currentUserId, request.Operation, request.DocumentIds.Count());

                BulkOperationResult result;
                var startTime = DateTime.UtcNow;

                switch (request.Operation.ToLowerInvariant())
                {
                    case "delete":
                        result = await _bulkOperationService.ExecuteBulkDeleteAsync(request.DocumentIds, currentUserId, request.Force);
                        break;
                    case "update":
                        if (request.Updates == null)
                        {
                            _logger.LogWarning("Bulk update operation missing update data for user {UserId}", currentUserId);
                            return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Update data is required for bulk update operations" } });
                        }
                        result = await _bulkOperationService.ExecuteBulkUpdateAsync(request.DocumentIds, request.Updates, currentUserId);
                        break;
                    default:
                        _logger.LogWarning("Invalid bulk operation type {Operation} for user {UserId}", request.Operation, currentUserId);
                        return BadRequest(new { error = new { code = "INVALID_OPERATION", message = $"Invalid operation type: {request.Operation}" } });
                }

                result.Duration = DateTime.UtcNow - startTime;

                _logger.LogInformation("Bulk {Operation} completed for user {UserId}. Processed: {Processed}, Successful: {Successful}, Failed: {Failed}", 
                    request.Operation, currentUserId, result.Results.Processed, result.Results.Successful, result.Results.Failed);

                var statusCode = result.Success ? 200 : (result.Results.Successful > 0 ? 207 : 400); // 207 for partial success

                return StatusCode(statusCode, new
                {
                    success = result.Success,
                    data = result,
                    message = $"Bulk {request.Operation} completed. {result.Results.Successful} successful, {result.Results.Failed} failed"
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Invalid bulk operation parameters by user {UserId}: {Message}", 
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error performing bulk operation for user {UserId}", User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Gets all available document categories with descriptions
        /// </summary>
        /// <returns>List of document category information</returns>
        [HttpGet("categories")]
        public async Task<IActionResult> GetDocumentCategories()
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Categories request without valid user ID");
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                _logger.LogInformation("User {UserId} requesting document categories", currentUserId);

                var categories = await _documentSearchService.GetDocumentCategoriesAsync();

                _logger.LogInformation("Returning {Count} document categories to user {UserId}", categories.Count(), currentUserId);

                return Ok(new
                {
                    success = true,
                    data = new DocumentCategoriesResponse
                    {
                        Categories = categories
                    },
                    message = "Document categories retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving document categories for user {UserId}", User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Gets documents associated with a DAO (by DAO ID)
        /// </summary>
        /// <param name="daoId">The DAO identifier</param>
        /// <returns>List of documents for the specified DAO</returns>
        [HttpGet("dao/{daoId}")]
        public async Task<IActionResult> GetDocumentsByDaoId(string daoId)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("DAO documents request without valid user ID for DAO {DaoId}", daoId);
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                if (string.IsNullOrWhiteSpace(daoId))
                {
                    _logger.LogWarning("Invalid DAO ID supplied by user {UserId}", currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "DAO ID is required" } });
                }

                _logger.LogInformation("User {UserId} requesting documents for DAO {DaoId}", currentUserId, daoId);

                var documents = await _documentService.GetByDaoIdAsync(daoId);
                var dtoList = DocumentMapper.ToDtos(documents);

                return Ok(new
                {
                    success = true,
                    data = dtoList,
                    message = "Documents retrieved successfully"
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Validation error retrieving DAO documents for {DaoId}: {Message}", daoId, ex.Message);
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents for DAO {DaoId}", daoId);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }
    }
}