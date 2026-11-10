using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Exceptions;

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
                    throw new KeyNotFoundException($"Document with ID '{documentId}' not found");
                }

                // Validate user permissions - this will throw DocumentOwnershipException if denied
                await _permissionService.ValidateModifyPermissionAsync(documentId, userId);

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
            catch (DocumentOwnershipException ex)
            {
                _logger.LogWarning("Ownership validation failed for document {DocumentId} update by user {UserId}: {ErrorCode} - {Message}",
                    documentId, userId, ex.ErrorCode, ex.Message);
                throw; // Re-throw to be handled by controller
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation error updating document {DocumentId} metadata", documentId);
                throw;
            }
            catch (KeyNotFoundException)
            {
                throw; // answered 404 by the controller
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

                // Validate user permissions - this will throw DocumentOwnershipException if denied
                try
                {
                    await _permissionService.ValidateDeletePermissionAsync(documentId, userId);
                }
                catch (DocumentOwnershipException ex)
                {
                    _logger.LogWarning("Ownership validation failed for document {DocumentId} deletion by user {UserId}: {ErrorCode} - {Message}",
                        documentId, userId, ex.ErrorCode, ex.Message);
                    return new DocumentDeletionResult
                    {
                        Success = false,
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        ErrorMessage = ex.Message,
                        ErrorCode = ex.ErrorCode,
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

        public async Task<DocumentDto> ReplaceDocumentFileAsync(string documentId, IFormFile newFile, string userId)
        {
            try
            {
                _logger.LogInformation("User {UserId} requesting file replacement for document {DocumentId}", userId, documentId);

                // Validate input parameters
                if (string.IsNullOrWhiteSpace(documentId))
                {
                    _logger.LogWarning("ReplaceDocumentFileAsync called with null or empty documentId");
                    throw new ArgumentException("Document ID is required", nameof(documentId));
                }

                if (string.IsNullOrWhiteSpace(userId))
                {
                    _logger.LogWarning("ReplaceDocumentFileAsync called with null or empty userId");
                    throw new ArgumentException("User ID is required", nameof(userId));
                }

                if (newFile == null || newFile.Length == 0)
                {
                    _logger.LogWarning("ReplaceDocumentFileAsync called with null or empty file");
                    throw new ArgumentException("New file is required and cannot be empty", nameof(newFile));
                }

                // Check if document exists
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    _logger.LogWarning("Document {DocumentId} not found for file replacement", documentId);
                    throw new KeyNotFoundException($"Document with ID '{documentId}' not found");
                }

                // Validate user permissions - this will throw DocumentOwnershipException if denied
                await _permissionService.ValidateModifyPermissionAsync(documentId, userId);

                _logger.LogDebug("Replacing file for document {DocumentId}. Original file: {OriginalUrl}, New file: {NewFileName} ({NewFileSize} bytes)",
                    documentId, document.Url, newFile.FileName, newFile.Length);

                // Store the old file path for cleanup
                var oldFilePath = document.Url;

                // Extract directory path from the existing document URL to maintain the same structure
                var directoryPath = ExtractDirectoryPathFromUrl(document.Url, document.DocumentableId);

                // Store the new file
                var storageResult = await _fileStorageService.StoreFileAsync(newFile, directoryPath);
                if (!storageResult.Success)
                {
                    _logger.LogError("Failed to store new file for document {DocumentId}: {ErrorMessage}", documentId, storageResult.ErrorMessage);
                    // a refused file (format, size, name) is the caller's to fix: answered 400 with the reason
                    if (FileStorageService.IsFileRefusal(storageResult.ErrorCode))
                        throw new ArgumentException(storageResult.ErrorMessage);
                    throw new InvalidOperationException($"Failed to store new file: {storageResult.ErrorMessage}");
                }

                // Generate new file URL
                var newFileUrl = GenerateFileUrl(storageResult.FilePath!, storageResult.FileName!);

                // Update document properties with new file information
                document.Url = newFileUrl;
                // The name carries the format (preview and the downloaded file's name): a .docx replacing a .pdf
                // must not stay "x.pdf". The base name the user chose is kept.
                document.Name = WithExtensionOf(document.Name, newFile.FileName);
                document.Size = newFile.Length;
                document.Type = _fileStorageService.AcceptedMimeType(newFile.FileName, newFile.ContentType) ?? newFile.ContentType;
                document.FileVersion += 1; // earlier reading records were for the old file
                document.UpdatedAt = DateTime.UtcNow;

                // Save the updated document
                await _documentRepository.UpdateAsync(document);
                _logger.LogInformation("Successfully updated document {DocumentId} with new file. New URL: {NewUrl}, Size: {NewSize} bytes",
                    documentId, newFileUrl, newFile.Length);

                // Try to clean up the old file (don't fail if this doesn't work)
                if (!string.IsNullOrWhiteSpace(oldFilePath))
                {
                    try
                    {
                        var oldFileDeleted = await _fileStorageService.DeleteFileAsync(oldFilePath);
                        if (oldFileDeleted)
                        {
                            _logger.LogDebug("Successfully deleted old file {OldFilePath} for document {DocumentId}", oldFilePath, documentId);
                        }
                        else
                        {
                            _logger.LogWarning("Could not delete old file {OldFilePath} for document {DocumentId}", oldFilePath, documentId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error deleting old file {OldFilePath} for document {DocumentId}. Continuing with operation.", oldFilePath, documentId);
                    }
                }

                _logger.LogInformation("Successfully replaced file for document {DocumentId} by user {UserId}", documentId, userId);

                // Return the updated document as DTO
                return DocumentMapper.ToDto(document);
            }
            catch (DocumentOwnershipException ex)
            {
                _logger.LogWarning("Ownership validation failed for file replacement of document {DocumentId} by user {UserId}: {ErrorCode} - {Message}",
                    documentId, userId, ex.ErrorCode, ex.Message);
                throw; // Re-throw to be handled by controller
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation error replacing file for document {DocumentId}", documentId);
                throw;
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Document {DocumentId} not found for file replacement", documentId);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Permission error replacing file for document {DocumentId}", documentId);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error replacing file for document {DocumentId} by user {UserId}", documentId, userId);
                throw new InvalidOperationException("An error occurred while replacing the document file", ex);
            }
        }

        /// <summary>The document name with the extension of the uploaded file (unchanged when they already match or the
        /// upload has none).</summary>
        public static string WithExtensionOf(string name, string? uploadedFileName)
        {
            var newExt = Path.GetExtension(uploadedFileName ?? string.Empty);
            if (string.IsNullOrEmpty(newExt)) return name;
            var oldExt = Path.GetExtension(name);
            if (string.Equals(oldExt, newExt, StringComparison.OrdinalIgnoreCase)) return name;
            var baseName = string.IsNullOrEmpty(oldExt) ? name : name[..^oldExt.Length];
            return baseName + newExt.ToLowerInvariant();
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
                        var pathFromUploads = filePath.Substring(uploadsIndex).Replace('\\', '/');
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

        /// <summary>
        /// Extracts the directory path from a document URL to maintain the same structure when replacing files
        /// </summary>
        /// <param name="documentUrl">The existing document URL</param>
        /// <param name="documentableId">The documentable ID for fallback</param>
        /// <returns>The directory path extracted from the URL</returns>
        private string ExtractDirectoryPathFromUrl(string documentUrl, string documentableId)
        {
            try
            {
                // Remove the leading slash if present
                var cleanUrl = documentUrl.TrimStart('/');

                // Check if it follows the expected pattern uploads/documents/{path}
                if (cleanUrl.StartsWith("uploads/documents/", StringComparison.OrdinalIgnoreCase))
                {
                    var pathAfterDocuments = cleanUrl.Substring("uploads/documents/".Length);

                    // If there's a filename at the end, remove it to get just the directory path
                    if (pathAfterDocuments.Contains('/'))
                    {
                        var lastSlashIndex = pathAfterDocuments.LastIndexOf('/');
                        var directoryPath = pathAfterDocuments.Substring(0, lastSlashIndex);
                        return directoryPath;
                    }
                    else
                    {
                        // If there's no slash after documents, it might be in the root documents folder
                        // In this case, we'll use just the documentableId to create a proper structure
                        return documentableId;
                    }
                }

                // Fallback to using the documentable ID if we can't extract a proper path
                // This maintains backward compatibility
                _logger.LogWarning("Could not extract directory path from URL: {DocumentUrl}. Using DocumentableId instead.", documentUrl);
                return documentableId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting directory path from URL: {DocumentUrl}. Using DocumentableId instead.", documentUrl);
                // Fallback to using the documentable ID
                return documentableId;
            }
        }
    }
}
