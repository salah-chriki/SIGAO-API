using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Exceptions;
using sigao.api.Utilities;
using sigao.api.Services;
using sigao.api.Models;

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
        private readonly IFileStorageService _fileStorageService;
        private readonly IProjectService _projectService;
        private readonly ILogger<DocumentsController> _logger;
        private readonly IDossierService _dossier;
        private readonly IPermissionService _permissions;

        public DocumentsController(
            IDocumentManagementService documentManagementService,
            IBulkOperationService bulkOperationService,
            IDocumentSearchService documentSearchService,
            IDocumentRepository documentRepository,
            IDocumentService documentService,
            IFileStorageService fileStorageService,
            IProjectService projectService,
            ILogger<DocumentsController> logger,
            IDossierService dossier,
            IPermissionService permissions)
        {
            _dossier = dossier;
            _permissions = permissions;
            _documentManagementService = documentManagementService;
            _bulkOperationService = bulkOperationService;
            _documentSearchService = documentSearchService;
            _documentRepository = documentRepository;
            _documentService = documentService;
            _fileStorageService = fileStorageService;
            _projectService = projectService;
            _logger = logger;
        }

        /// <summary>
        /// Uploads a new document with file validation and storage
        /// </summary>
        /// <param name="request">The upload request containing file and metadata</param>
        /// <returns>Created document or error response</returns>
        [HttpPost("upload")]
        public async Task<IActionResult> UploadDocument([FromForm] UploadDocumentRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Upload attempt without valid user ID");
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for document upload by user {UserId}", currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Invalid upload request", details = ModelState } });
                }

                // Validate file
                if (request.File == null || request.File.Length == 0)
                {
                    _logger.LogWarning("Empty file upload attempt by user {UserId}", currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "File is required and cannot be empty" } });
                }

                _logger.LogInformation("User {UserId} uploading document: {DocumentName} ({FileSize} bytes) for DAO {DaoId}",
                    currentUserId, request.Name, request.File.Length, request.DaoId);

                // DaoId names the storage folder too: only an existing project or DAO in the caller's scope (audit SEC-04, SEC-05)
                if (await this.DenyUnlessInScopeAsync(_projectService, request.DaoId) is { } denied)
                {
                    return denied is NotFoundObjectResult
                        ? BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "DaoId is not a known project or DAO" } })
                        : denied;
                }

                if (await _dossier.EditRefusalAsync(request.DaoId) is { } uploadRefusal) return StageLocked(uploadRefusal);
                if (await TakenByAsync(request.DaoId, request.Category, null) is { } holder) return CategoryTaken(holder);

                // Store the file using FileStorageService with standardized path
                var storageResult = await _fileStorageService.StoreFileAsync(request.File, request.DaoId);

                if (!storageResult.Success)
                {
                    _logger.LogError("File storage failed for document {DocumentName} by user {UserId}: {ErrorMessage}",
                        request.Name, currentUserId, storageResult.ErrorMessage);
                    // a refused file (format, size, name) is the caller's to fix: 400 / 413, not a server fault
                    var status = storageResult.ErrorCode == "FILE_TOO_LARGE" ? 413
                        : storageResult.ErrorCode == "VIRUS_SCAN_UNAVAILABLE" ? 503
                        : FileStorageService.IsFileRefusal(storageResult.ErrorCode) ? 400 : 500;
                    return StatusCode(status, new { error = new { code = storageResult.ErrorCode, message = storageResult.ErrorMessage } });
                }

                // Generate accessible URL for the stored file
                var fileUrl = GenerateFileUrl(storageResult.FilePath!, storageResult.FileName!);

                // Create document record in database
                var createDocumentRequest = new CreateDocumentRequest
                {
                    Name = request.Name,
                    Url = fileUrl,
                    Size = request.File.Length,
                    Category = request.Category,
                    // browsers send no type (or a generic one) for Office files on a workstation without Office
                    Type = _fileStorageService.AcceptedMimeType(request.File.FileName, request.File.ContentType) ?? request.File.ContentType,
                    DaoId = request.DaoId,
                    UploadedBy = currentUserId // Capture document ownership
                };

                Document createdDocument;
                try
                {
                    createdDocument = await _documentService.CreateDocumentAsync(createDocumentRequest);
                }
                catch
                {
                    // no record: don't leave the stored file behind
                    await _fileStorageService.DeleteFileAsync(fileUrl);
                    throw;
                }
                var documentDto = DocumentMapper.ToDto(createdDocument);

                _logger.LogInformation("Successfully uploaded document {DocumentId} for user {UserId}",
                    createdDocument.Id, currentUserId);
                await _dossier.AuditAsync(AuditOperations.DocumentUpload, createdDocument.Id, createdDocument.Name,
                    new { projectId = request.DaoId, category = createdDocument.Category.ToString(), size = createdDocument.Size, type = createdDocument.Type });

                return CreatedAtAction(nameof(GetDocumentsByDaoId), new { daoId = request.DaoId }, new
                {
                    success = true,
                    document = documentDto,
                    message = "Document uploaded successfully"
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Validation error uploading document by user {UserId}: {Message}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Operation error uploading document by user {UserId}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "OPERATION_ERROR", message = ex.Message } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error uploading document by user {UserId}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Replaces a document file while keeping existing metadata
        /// </summary>
        /// <param name="documentId">The ID of the document to replace</param>
        /// <param name="request">The replacement request containing the new file</param>
        /// <returns>Updated document or error response</returns>
        [HttpPut("{documentId}/replace-file")]
        public async Task<IActionResult> ReplaceDocumentFile(string documentId, [FromForm] ReplaceDocumentFileRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    _logger.LogWarning("Replace file attempt without valid user ID for document {DocumentId}", documentId);
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for document {DocumentId} file replacement by user {UserId}", documentId, currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Invalid request data", details = ModelState } });
                }

                // Validate file
                if (request.File == null || request.File.Length == 0)
                {
                    _logger.LogWarning("Empty file replacement attempt for document {DocumentId} by user {UserId}", documentId, currentUserId);
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "File is required and cannot be empty" } });
                }

                _logger.LogInformation("User {UserId} attempting to replace file for document {DocumentId} with {FileName} ({FileSize} bytes)",
                    currentUserId, documentId, request.File.FileName, request.File.Length);

                var before = await _documentRepository.GetByIdAsync(documentId);
                if (before != null && await _dossier.EditRefusalAsync(before.DocumentableId) is { } replaceRefusal) return StageLocked(replaceRefusal);
                var previousSize = before?.Size;
                var previousVersion = before?.FileVersion;
                var previousOwner = before?.UploadedBy;
                var previousName = before?.Name;

                var updatedDocument = await _documentManagementService.ReplaceDocumentFileAsync(documentId, request.File, currentUserId);
                await _dossier.AuditAsync(AuditOperations.DocumentReplace, documentId, updatedDocument.Name,
                    new { previousName, previousSize, previousVersion, size = request.File.Length, type = request.File.ContentType, uploadedBy = previousOwner });

                _logger.LogInformation("Successfully replaced file for document {DocumentId} by user {UserId}", documentId, currentUserId);

                return Ok(new
                {
                    success = true,
                    document = updatedDocument,
                    message = "Document file replaced successfully"
                });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Document {DocumentId} not found for file replacement by user {UserId}: {Message}",
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return NotFound(new { error = new { code = "DOCUMENT_NOT_FOUND", message = ex.Message } });
            }
            catch (DocumentOwnershipException ex)
            {
                OwnershipErrorHelper.LogOwnershipViolation(_logger, ex, HttpContext);
                var errorResponse = OwnershipErrorHelper.CreateOwnershipErrorResponse(ex, HttpContext);
                var statusCode = OwnershipErrorHelper.GetStatusCodeForOwnershipError(ex.ErrorCode);
                return StatusCode(statusCode, errorResponse);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning("Permission denied for document {DocumentId} file replacement by user {UserId}: {Message}",
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Validation error replacing file for document {DocumentId} by user {UserId}: {Message}",
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value, ex.Message);
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Operation error replacing file for document {DocumentId} by user {UserId}",
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "OPERATION_ERROR", message = ex.Message } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error replacing file for document {DocumentId} by user {UserId}",
                    documentId, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }

        /// <summary>
        /// Downloads a document with proper authentication and authorization
        /// </summary>
        /// <param name="documentId">The ID of the document to download</param>
        /// <param name="preview">
        /// true when the in-page viewer fetches the file: same permission check, but no Content-Disposition (some
        /// browsers turn an "attachment" answer to fetch() into an empty download). Nothing is recorded either way.
        /// </param>
        /// <returns>File stream with appropriate headers or error response</returns>
        [HttpGet("{documentId}/download")]
        public async Task<IActionResult> DownloadDocument(string documentId, [FromQuery] bool preview = false)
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
                        // the row exists but its file is gone: still "not found" for the client, not a server fault
                        "DOCUMENT_NOT_FOUND" or "FILE_NOT_FOUND" => NotFound(new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        // GetDocumentForDownloadAsync reports a denied read as PERMISSION_ERROR
                        "PERMISSION_DENIED" or "PERMISSION_ERROR" => Forbid(),
                        _ => StatusCode(500, new { error = new { code = result.ErrorCode, message = result.ErrorMessage } })
                    };
                }

                _logger.LogInformation("Successfully serving download for document {DocumentId} to user {UserId}",
                    documentId, currentUserId);

                // The download keeps its "attachment" name; the preview gets the bytes only
                var response = preview
                    ? File(result.FileStream!, result.ContentType!)
                    : File(result.FileStream!, result.ContentType!, result.FileName);

                // Validators: an entity tag must be a quoted string (RFC 9110 §8.8.3)
                if (!string.IsNullOrEmpty(result.ETag))
                {
                    Response.Headers["ETag"] = result.ETag.StartsWith('"') ? result.ETag : $"\"{result.ETag}\"";
                }

                if (result.LastModified.HasValue)
                {
                    Response.Headers["Last-Modified"] = result.LastModified.Value.ToString("R");
                }

                // Procurement documents: never kept by a shared cache or on a shared workstation's disk
                Response.Headers["Cache-Control"] = "private, no-store";
                // Opened directly in a tab, the file can't run anything in SIGAO's origin
                Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'; sandbox";
                Response.Headers["X-Content-Type-Options"] = "nosniff";
                Response.Headers["Content-Length"] = result.FileSize.ToString(CultureInfo.InvariantCulture);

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
        /// <param name="reason">Why the document is deleted, kept in the audit log</param>
        /// <returns>Deletion result or error response</returns>
        [HttpDelete("{documentId}")]
        public async Task<IActionResult> DeleteDocument(string documentId, [FromQuery] string? reason = null)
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

                var doomed = await _documentRepository.GetByIdAsync(documentId);
                var doomedName = doomed?.Name;
                var doomedProject = doomed?.DocumentableId;
                var doomedCategory = doomed?.Category.ToString();
                var doomedOwner = doomed?.UploadedBy;
                var doomedVersion = doomed?.FileVersion;
                if (doomed != null)
                {
                    if (await _dossier.EditRefusalAsync(doomed.DocumentableId) is { } deleteRefusal) return StageLocked(deleteRefusal);
                    // a withdrawal always says why (document versions, step 5): the reason stays on the document and in the archive
                    if (_dossier.Enabled && (reason?.Trim().Length ?? 0) < 5)
                    {
                        return BadRequest(new { error = new { code = "REASON_REQUIRED", message = "Indiquez le motif du retrait (5 caractères au moins)." } });
                    }
                }

                var result = await _documentManagementService.DeleteDocumentAsync(documentId, currentUserId, reason);

                if (!result.Success)
                {
                    _logger.LogWarning("Delete failed for document {DocumentId} by user {UserId}: {ErrorMessage}",
                        documentId, currentUserId, result.ErrorMessage);

                    return result.ErrorCode switch
                    {
                        "DOCUMENT_NOT_FOUND" => NotFound(new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        "PERMISSION_DENIED" => Forbid(),
                        "DOCUMENT_IN_USE" => Conflict(new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        "SERVER_ERROR" or null => StatusCode(500, new { error = new { code = result.ErrorCode, message = result.ErrorMessage } }),
                        // the ownership rules' refusals (not the uploader, uploader inactive…): forbidden, with the reason
                        _ => StatusCode(OwnershipErrorHelper.GetStatusCodeForOwnershipError(result.ErrorCode),
                            new { error = new { code = result.ErrorCode, message = result.ErrorMessage } })
                    };
                }

                _logger.LogInformation("Successfully deleted document {DocumentId} by user {UserId}", documentId, currentUserId);
                await _dossier.AuditAsync(AuditOperations.DocumentDelete, documentId, doomedName,
                    new { projectId = doomedProject, category = doomedCategory, uploadedBy = doomedOwner, fileVersion = doomedVersion, reason });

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

                var previous = await _documentRepository.GetByIdAsync(documentId);
                if (previous != null && await _dossier.EditRefusalAsync(previous.DocumentableId) is { } updateRefusal) return StageLocked(updateRefusal);
                if (previous != null && request.Category is { } movedTo && movedTo != previous.Category
                    && await TakenByAsync(previous.DocumentableId, movedTo, previous.Id) is { } occupant) return CategoryTaken(occupant);
                var was = previous == null ? null : new { previous.Name, category = previous.Category.ToString(), previous.Description };

                var updatedDocument = await _documentManagementService.UpdateDocumentMetadataAsync(documentId, request, currentUserId);
                await _dossier.AuditAsync(AuditOperations.DocumentUpdate, documentId, updatedDocument.Name,
                    new { before = was, after = new { request.Name, category = request.Category?.ToString(), request.Description } });

                _logger.LogInformation("Successfully updated document {DocumentId} by user {UserId}", documentId, currentUserId);

                return Ok(new
                {
                    success = true,
                    document = updatedDocument,
                    message = "Document updated successfully"
                });
            }
            catch (DocumentOwnershipException ex)
            {
                OwnershipErrorHelper.LogOwnershipViolation(_logger, ex, HttpContext);
                var errorResponse = OwnershipErrorHelper.CreateOwnershipErrorResponse(ex, HttpContext);
                var statusCode = OwnershipErrorHelper.GetStatusCodeForOwnershipError(ex.ErrorCode);
                return StatusCode(statusCode, errorResponse);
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

                _logger.LogDebug("User {UserId} searching documents with filters: Search={Search}, Category={Category}, ProjectId={ProjectId}, Limit={Limit}, Offset={Offset}",
                    currentUserId, request.Search, request.Category, request.ProjectId, request.Limit, request.Offset);

                var result = await _documentSearchService.SearchDocumentsAsync(request, currentUserId, await User.AccessibleProjectIdsAsync(_projectService));

                _logger.LogDebug("Document search completed for user {UserId}. Found {TotalCount} documents, returning {DocumentCount} results",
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

                // The single-document endpoints' gates apply to each document here too (security audit R3-01): the
                // dossier's stage must let the caller change documents, and a fix of an inactive uploader's file needs
                // the reason only the single DELETE takes. One refusal refuses the whole request, before any change.
                var targets = (await _documentRepository.GetDocumentsByIdsAsync(request.DocumentIds.ToList())).ToList();
                foreach (var target in targets)
                {
                    if (await _dossier.EditRefusalAsync(target.DocumentableId) is { } refusal)
                    {
                        _logger.LogWarning("Bulk {Operation} refused for user {UserId}: document {DocumentId} is stage-locked",
                            request.Operation, currentUserId, target.Id);
                        return StageLocked(refusal);
                    }
                    if (target.UploadedBy != currentUserId && await _permissions.SmMayFixInactiveOwnerAsync(target, currentUserId))
                    {
                        return BadRequest(new { error = new { code = "REASON_REQUIRED", message = "Supprimez ou modifiez ce document seul, en indiquant le motif." } });
                    }
                }

                // one document per piece: a bulk move may not put two files in one piece, nor one where a file already is
                if (request.Operation.Equals("update", StringComparison.OrdinalIgnoreCase) && request.Updates?.Category is { } bulkCategory
                    && DocumentManagementService.HoldsOneDocument(bulkCategory))
                {
                    foreach (var dossier in targets.Where(t => t.Category != bulkCategory).GroupBy(t => t.DocumentableId))
                    {
                        if (dossier.Count() > 1) return CategoryTaken(dossier.Skip(1).First());
                        if (await TakenByAsync(dossier.Key, bulkCategory, dossier.First().Id) is { } occupant) return CategoryTaken(occupant);
                    }
                }

                if (_dossier.Enabled && request.Operation.Equals("delete", StringComparison.OrdinalIgnoreCase)
                    && (request.Reason?.Trim().Length ?? 0) < 5)
                {
                    return BadRequest(new { error = new { code = "REASON_REQUIRED", message = "Indiquez le motif du retrait (5 caractères au moins)." } });
                }

                _logger.LogInformation("User {UserId} performing bulk {Operation} on {Count} documents",
                    currentUserId, request.Operation, request.DocumentIds.Count());

                BulkOperationResult result;
                var startTime = DateTime.UtcNow;

                switch (request.Operation.ToLowerInvariant())
                {
                    case "delete":
                        result = await _bulkOperationService.ExecuteBulkDeleteAsync(request.DocumentIds, currentUserId, request.Force, request.Reason?.Trim());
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

                // the same audit rows the single endpoints write, one per document changed
                var byId = targets.ToDictionary(t => t.Id);
                foreach (var done in result.Details.Where(d => d.Status == "success" && byId.ContainsKey(d.DocumentId)))
                {
                    var doc = byId[done.DocumentId];
                    if (request.Operation.Equals("delete", StringComparison.OrdinalIgnoreCase))
                    {
                        await _dossier.AuditAsync(AuditOperations.DocumentDelete, doc.Id, doc.Name,
                            new { projectId = doc.DocumentableId, category = doc.Category.ToString(), uploadedBy = doc.UploadedBy, fileVersion = doc.FileVersion, bulk = true });
                    }
                    else
                    {
                        await _dossier.AuditAsync(AuditOperations.DocumentUpdate, doc.Id, doc.Name,
                            new { after = new { category = request.Updates?.Category?.ToString(), request.Updates?.Description }, bulk = true });
                    }
                }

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

                _logger.LogDebug("User {UserId} requesting document categories", currentUserId);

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

                _logger.LogDebug("User {UserId} requesting documents for DAO {DaoId}", currentUserId, daoId);

                if (await this.DenyUnlessInScopeAsync(_projectService, daoId) is { } denied) return denied;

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

        public class ConsultationRequest
        {
            /// <summary>"preview" or "download"</summary>
            public string Method { get; set; } = "preview";
        }

        /// <summary>
        /// Records that the caller read the current version of a document at the DAO's current stage (dossier v2,
        /// decision 5). Idempotent: reading again returns the first record.
        /// </summary>
        [HttpPost("{documentId}/consultations")]
        public async Task<IActionResult> RecordConsultation(string documentId, [FromBody] ConsultationRequest? request)
        {
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
                return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null)
                return NotFound(new { error = new { code = "DOCUMENT_NOT_FOUND", message = "Document not found" } });
            if (await this.DenyUnlessInScopeAsync(_projectService, document.DocumentableId) is { } denied) return denied;
            var record = await _dossier.RecordConsultationAsync(document, currentUserId, request?.Method ?? "preview");
            return Ok(new { success = true, data = record });
        }

        /// <summary>
        /// Reading records of a DAO's documents: every reader and version, or with ?mine=current only the caller's
        /// records that still count (current file version, current stage), which is what the gates check.
        /// </summary>
        [HttpGet("dao/{daoId}/consultations")]
        public async Task<IActionResult> GetConsultations(string daoId, [FromQuery] string? mine = null)
        {
            if (await this.DenyUnlessInScopeAsync(_projectService, daoId) is { } denied) return denied;
            var currentFor = mine == "current" ? User.FindFirst(ClaimTypes.NameIdentifier)?.Value : null;
            return Ok(new { success = true, data = await _dossier.ConsultationsAsync(daoId, currentFor) });
        }

        /// <summary>
        /// What happened to a document, oldest first: deposit, file replacements (versions), renames and moves, reads.
        /// Read from AuditLogs, for anyone who may see the DAO.
        /// </summary>
        [HttpGet("{documentId}/history")]
        public async Task<IActionResult> GetDocumentHistory(string documentId)
        {
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null)
                return NotFound(new { error = new { code = "DOCUMENT_NOT_FOUND", message = "Document not found" } });
            if (await this.DenyUnlessInScopeAsync(_projectService, document.DocumentableId) is { } denied) return denied;
            return Ok(new { success = true, data = await _dossier.HistoryAsync(document) });
        }

        /// <summary>
        /// Every file the document has had, oldest first, with its SHA-256 (document versions, step 2). Versions older
        /// than the first one listed were deleted by the replace of before 2026-11-16: <c>earliestKept</c> says so.
        /// </summary>
        [HttpGet("{documentId}/versions")]
        public async Task<IActionResult> GetDocumentVersions(string documentId)
        {
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null)
                return NotFound(new { error = new { code = "DOCUMENT_NOT_FOUND", message = "Document not found" } });
            if (await this.DenyUnlessInScopeAsync(_projectService, document.DocumentableId) is { } denied) return denied;

            var versions = await _documentRepository.GetVersionsAsync(documentId);
            var names = await _documentRepository.GetUserNamesAsync(versions.Where(v => v.UploadedBy != null).Select(v => v.UploadedBy!));
            return Ok(new
            {
                success = true,
                data = new
                {
                    documentId,
                    currentVersion = document.FileVersion,
                    earliestKept = versions.Count > 0 ? versions[0].Number : (int?)null,
                    versions = versions.Select(v => new
                    {
                        number = v.Number,
                        fileName = v.FileName,
                        size = v.Size,
                        contentType = v.ContentType,
                        sha256 = v.Sha256,
                        uploadedBy = v.UploadedBy,
                        uploadedByName = v.UploadedBy != null && names.TryGetValue(v.UploadedBy, out var name) ? name : null,
                        recordedAt = v.CreatedAt,
                        backfilled = v.Backfilled,
                        current = v.Number == document.FileVersion,
                    }),
                },
            });
        }

        /// <summary>One version's file, with the same headers and read rule as the current file's download.</summary>
        [HttpGet("{documentId}/versions/{number:int}/download")]
        public async Task<IActionResult> DownloadDocumentVersion(string documentId, int number, [FromQuery] bool preview = false)
        {
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
                return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });

            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null)
                return NotFound(new { error = new { code = "DOCUMENT_NOT_FOUND", message = "Document not found" } });
            if (!await _permissions.CanReadDocumentAsync(documentId, currentUserId)) return Forbid();

            var version = (await _documentRepository.GetVersionsAsync(documentId)).FirstOrDefault(v => v.Number == number);
            if (version == null)
                return NotFound(new { error = new { code = "VERSION_NOT_FOUND", message = "Cette version n'a pas été conservée." } });

            var info = await _fileStorageService.GetFileInfoAsync(version.StoragePath);
            var stream = info == null ? null : await _fileStorageService.GetFileStreamAsync(version.StoragePath);
            if (info == null || stream == null)
            {
                _logger.LogWarning("Version {Version} of document {DocumentId} has no file at {Path}", number, documentId, version.StoragePath);
                return NotFound(new { error = new { code = "FILE_NOT_FOUND", message = "Le fichier de cette version est introuvable." } });
            }

            var contentType = version.ContentType ?? _fileStorageService.GetMimeType(version.StoragePath);
            var response = preview ? File(stream, contentType) : File(stream, contentType, version.FileName);
            Response.Headers["Cache-Control"] = "private, no-store";
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'; sandbox";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Content-Length"] = info.Length.ToString(CultureInfo.InvariantCulture);
            if (version.Sha256 != null) Response.Headers["ETag"] = $"\"{version.Sha256}\"";
            return response;
        }

        private ObjectResult StageLocked(string message) =>
            StatusCode(403, new { error = new { code = "STAGE_LOCKED", message } });

        /// <summary>
        /// The document that already fills this piece of the dossier, when the piece holds one document (all but « Autre »):
        /// a new file for it is a new version of that document (PUT replace-file), never a second document.
        /// </summary>
        private async Task<Document?> TakenByAsync(string documentableId, DocumentCategory category, string? exceptId)
        {
            if (!DocumentManagementService.HoldsOneDocument(category)) return null;
            return (await _documentRepository.GetDocumentsByDocumentableIdAsync(documentableId))
                .FirstOrDefault(d => d.Category == category && d.Id != exceptId);
        }

        private ObjectResult CategoryTaken(Document holder) => StatusCode(409, new
        {
            error = new
            {
                code = "CATEGORY_HAS_DOCUMENT",
                message = "Cette pièce a déjà son document : déposez plutôt une nouvelle version de celui-ci.",
                documentId = holder.Id,
            }
        });

        /// <summary>
        /// Generates a publicly accessible URL for a stored file
        /// </summary>
        /// <param name="filePath">The stored file path</param>
        /// <param name="fileName">The file name</param>
        /// <returns>Accessible URL for the file</returns>
        private string GenerateFileUrl(string filePath, string fileName)
        {
            try
            {
                // Check if the path already contains the uploads/documents pattern
                if (filePath.Contains("uploads") && filePath.Contains("documents"))
                {
                    // Extract the part after uploads/documents
                    var uploadsIndex = filePath.IndexOf("uploads", StringComparison.OrdinalIgnoreCase);
                    if (uploadsIndex >= 0)
                    {
                        var pathFromUploads = filePath[uploadsIndex..].Replace('\\', '/');
                        return $"/{pathFromUploads}";
                    }
                }

                // Otherwise, construct the proper path for the static file endpoint
                return $"/uploads/documents/{fileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating file URL for path: {FilePath}", filePath);
                // Fallback to a basic URL structure using just the filename
                return $"/uploads/documents/{fileName}";
            }
        }
    }
}
