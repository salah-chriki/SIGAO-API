using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for core document management operations including download, update, and delete
    /// </summary>
    public class DocumentManagementService : IDocumentManagementService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IPermissionService _permissionService;
        private readonly IDocumentService _documentService;
        private readonly ILogger<DocumentManagementService> _logger;

        public DocumentManagementService(
            IDocumentRepository documentRepository,
            IFileStorageService fileStorageService,
            IPermissionService permissionService,
            IDocumentService documentService,
            ILogger<DocumentManagementService> logger)
        {
            _documentRepository = documentRepository;
            _fileStorageService = fileStorageService;
            _permissionService = permissionService;
            _documentService = documentService;
            _logger = logger;
        }

        public async Task<DocumentDownloadResult> GetDocumentForDownloadAsync(string documentId, string userId)
        {
            try
            {
                _logger.LogInformation("User {UserId} requesting download for document {DocumentId}", userId, documentId);

                // Validate input parameters
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    _logger.LogWarning("GetDocumentForDownloadAsync called with null or empty documentId");
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "Document ID is required",
                        ErrorCode = "VALIDATION_ERROR"
                    };
                }

                if (string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("GetDocumentForDownloadAsync called with null or empty userId");
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "User ID is required",
                        ErrorCode = "AUTH_ERROR"
                    };
                }

                // Check if document exists
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found", documentId);
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "Document not found",
                        ErrorCode = "DOCUMENT_NOT_FOUND"
                    };
                }

                // Check user permissions
                var canRead = await _permissionService.CanReadDocumentAsync(documentId, userId);
                if (!canRead)
                {
                    _logger.LogWarning("User {UserId} does not have permission to read document {DocumentId}", userId, documentId);
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "You do not have permission to access this document",
                        ErrorCode = "PERMISSION_ERROR"
                    };
                }

                // Check if file exists on disk
                if (!await _fileStorageService.FileExistsAsync(document.Url))
                {
                    _logger.LogError("Physical file not found for document {DocumentId} at path {FilePath}", documentId, document.Url);
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "Document file not found on server",
                        ErrorCode = "FILE_NOT_FOUND"
                    };
                }

                // Get file information
                var fileInfo = await _fileStorageService.GetFileInfoAsync(document.Url);
                if (fileInfo == null)
                {
                    _logger.LogError("Could not get file information for document {DocumentId}", documentId);
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "Could not access document file",
                        ErrorCode = "FILE_ACCESS_ERROR"
                    };
                }

                // Get file stream
                var fileStream = await _fileStorageService.GetFileStreamAsync(document.Url);
                if (fileStream == null)
                {
                    _logger.LogError("Could not open file stream for document {DocumentId}", documentId);
                    return new DocumentDownloadResult
                    {
                        Success = false,
                        ErrorMessage = "Could not open document file",
                        ErrorCode = "FILE_STREAM_ERROR"
                    };
                }

                // Generate content type and ETag
                var contentType = _fileStorageService.GetMimeType(document.Url);
                var etag = _fileStorageService.GenerateETag(document.Url, fileInfo.LastWriteTime);

                _logger.LogInformation("Successfully prepared document {DocumentId} for download by user {UserId}", documentId, userId);

                return new DocumentDownloadResult
                {
                    Success = true,
                    FileStream = fileStream,
                    FileName = document.Name,
                    ContentType = contentType,
                    FileSize = document.Size,
                    ETag = etag,
                    LastModified = fileInfo.LastWriteTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error preparing document {DocumentId} for download by user {UserId}", documentId, userId);
                return new DocumentDownloadResult
                {
                    Success = false,
                    ErrorMessage = "An error occurred while preparing the document for download",
                    ErrorCode = "SERVER_ERROR"
                };
            }
        }

        public async Task<DocumentDto> UpdateDocumentMetadataAsync(string documentId, UpdateDocumentRequest request, string userId)
        {
            try
            {
                _logger.LogInformation("User {UserId} requesting metadata update for document {DocumentId}", userId, documentId);

                // Validate input parameters
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    _logger.LogWarning("UpdateDocumentMetadataAsync called with null or empty documentId");
                    throw new ArgumentException("Document ID is required", nameof(documentId));
                }

                if (string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("UpdateDocumentMetadataAsync called with null or empty userId");
                    throw new ArgumentException("User ID is required", nameof(userId));
                }

                if (request == null)
                {
                    _logger.LogWarning("UpdateDocumentMetadataAsync called with null request");
                    throw new ArgumentNullException(nameof(request), "Update request is required");
                }

                // Check if document exists
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found for update", documentId);
                    throw new InvalidOperationException("Document not found");
                }

                // Check user permissions
                var canModify = await _permissionService.CanModifyDocumentAsync(documentId, userId);
                if (!canModify)
                {
                    _logger.LogWarning("User {UserId} does not have permission to modify document {DocumentId}", userId, documentId);
                    throw new UnauthorizedAccessException("You do not have permission to modify this document");
                }

                // Validate the update request
                ValidateUpdateRequest(request);

                // Apply updates only for non-null values
                var hasChanges = false;

                if (!string.IsNullOrWhiteSpace(request.Name) && request.Name != document.Name)
                {
                    document.Name = request.Name.Trim();
                    hasChanges = true;
                    _logger.LogDebug("Updated document {DocumentId} name to: {NewName}", documentId, document.Name);
                }

                if (request.Category.HasValue && request.Category.Value != document.Category)
                {
                    document.Category = request.Category.Value;
                    hasChanges = true;
                    _logger.LogDebug("Updated document {DocumentId} category to: {NewCategory}", documentId, document.Category);
                }

                if (request.Description != null && request.Description != document.Description)
                {
                    document.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
                    hasChanges = true;
                    _logger.LogDebug("Updated document {DocumentId} description", documentId);
                }

                if (!hasChanges)
                {
                    _logger.LogInformation("No changes detected for document {DocumentId} update request", documentId);
                }
                else
                {
                    // Update the document
                    document.UpdatedAt = DateTime.UtcNow;
                    await _documentRepository.UpdateAsync(document);
                    _logger.LogInformation("Successfully updated metadata for document {DocumentId} by user {UserId}", documentId, userId);
                }

                // Return the updated document as DTO
                return DocumentMapper.ToDto(document);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation error updating document {DocumentId} metadata", documentId);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Permission error updating document {DocumentId} metadata", documentId);
                throw;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Document {DocumentId} not found for update", documentId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating metadata for document {DocumentId} by user {UserId}", documentId, userId);
                throw new InvalidOperationException("An error occurred while updating the document metadata", ex);
            }
        }

        public async Task<DocumentDeletionResult> DeleteDocumentAsync(string documentId, string userId)
        {
            try
            {
                _logger.LogInformation("User {UserId} requesting deletion of document {DocumentId}", userId, documentId);

                // Validate input parameters
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    _logger.LogWarning("DeleteDocumentAsync called with null or empty documentId");
                    return new DocumentDeletionResult
                    {
                        Success = false,
                        ErrorMessage = "Document ID is required",
                        ErrorCode = "VALIDATION_ERROR"
                    };
                }

                if (string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("DeleteDocumentAsync called with null or empty userId");
                    return new DocumentDeletionResult
                    {
                        Success = false,
                        ErrorMessage = "User ID is required",
                        ErrorCode = "AUTH_ERROR"
                    };
                }

                // Check if document exists
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found for deletion", documentId);
                    return new DocumentDeletionResult
                    {
                        Success = false,
                        DocumentId = documentId,
                        ErrorMessage = "Document not found",
                        ErrorCode = "DOCUMENT_NOT_FOUND",
                        DeletionTimestamp = DateTime.UtcNow
                    };
                }

                // Check user permissions
                var canDelete = await _permissionService.CanDeleteDocumentAsync(documentId, userId);
                if (!canDelete)
                {
                    _logger.LogWarning("User {UserId} does not have permission to delete document {DocumentId}", userId, documentId);
                    return new DocumentDeletionResult
                    {
                        Success = false,
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        ErrorMessage = "You do not have permission to delete this document",
                        ErrorCode = "PERMISSION_ERROR",
                        DeletionTimestamp = DateTime.UtcNow
                    };
                }

                // Check if document is referenced by active projects
                var isReferenced = await _documentRepository.IsDocumentReferencedByActiveProjectAsync(documentId);
                if (isReferenced)
                {
                    _logger.LogWarning("Cannot delete document {DocumentId} as it is referenced by active projects", documentId);
                    return new DocumentDeletionResult
                    {
                        Success = false,
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        ErrorMessage = "Cannot delete document as it is referenced by active projects",
                        ErrorCode = "DOCUMENT_IN_USE",
                        Details = "The document is currently being used by one or more active projects and cannot be deleted",
                        DeletionTimestamp = DateTime.UtcNow
                    };
                }

                var documentName = document.Name;
                var filePath = document.Url;

                // Delete the database record first
                await _documentRepository.DeleteAsync(documentId);
                _logger.LogDebug("Deleted document {DocumentId} from database", documentId);

                // Delete the physical file
                var fileDeleted = false;
                if (!string.IsNullOrWhiteSpace(filePath))
                {
                    fileDeleted = await _fileStorageService.DeleteFileAsync(filePath);
                    if (fileDeleted)
                    {
                        _logger.LogDebug("Deleted physical file for document {DocumentId} at path {FilePath}", documentId, filePath);
                    }
                    else
                    {
                        _logger.LogWarning("Could not delete physical file for document {DocumentId} at path {FilePath}", documentId, filePath);
                    }
                }

                _logger.LogInformation("Successfully deleted document {DocumentId} by user {UserId}", documentId, userId);

                return new DocumentDeletionResult
                {
                    Success = true,
                    DocumentId = documentId,
                    DocumentName = documentName,
                    DeletionTimestamp = DateTime.UtcNow,
                    Details = fileDeleted ? "Document and file deleted successfully" : "Document deleted, but physical file could not be removed"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document {DocumentId} by user {UserId}", documentId, userId);
                return new DocumentDeletionResult
                {
                    Success = false,
                    DocumentId = documentId,
                    ErrorMessage = "An error occurred while deleting the document",
                    ErrorCode = "SERVER_ERROR",
                    DeletionTimestamp = DateTime.UtcNow
                };
            }
        }

        public async Task<bool> CanUserAccessDocumentAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    return false;
                }

                return await _permissionService.CanReadDocumentAsync(documentId, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking document access for user {UserId} and document {DocumentId}", userId, documentId);
                return false;
            }
        }

        public async Task<bool> CanUserModifyDocumentAsync(string documentId, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    return false;
                }

                return await _permissionService.CanModifyDocumentAsync(documentId, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking document modify permission for user {UserId} and document {DocumentId}", userId, documentId);
                return false;
            }
        }

        /// <summary>
        /// Validates the update request for business rules
        /// </summary>
        /// <param name="request">The update request to validate</param>
        /// <exception cref="ArgumentException">Thrown when validation fails</exception>
        private void ValidateUpdateRequest(UpdateDocumentRequest request)
        {
            // Validate name if provided
            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                if (request.Name.Length > 255)
                {
                    throw new ArgumentException("Document name cannot exceed 255 characters", nameof(request.Name));
                }

                // Check for invalid characters in file name
                var invalidChars = Path.GetInvalidFileNameChars();
                if (request.Name.IndexOfAny(invalidChars) >= 0)
                {
                    throw new ArgumentException("Document name contains invalid characters", nameof(request.Name));
                }
            }

            // Validate description if provided
            if (request.Description != null && request.Description.Length > 1000)
            {
                throw new ArgumentException("Description cannot exceed 1000 characters", nameof(request.Description));
            }

            // Validate category if provided
            if (request.Category.HasValue)
            {
                if (!Enum.IsDefined(typeof(DocumentCategory), request.Category.Value))
                {
                    throw new ArgumentException("Invalid document category", nameof(request.Category));
                }
            }
        }
    }
}