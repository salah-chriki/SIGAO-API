using Microsoft.Extensions.Logging;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using System.Diagnostics;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for handling bulk operations on documents
    /// </summary>
    public class BulkOperationService : IBulkOperationService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IPermissionService _permissionService;
        private readonly IDocumentService _documentService;
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<BulkOperationService> _logger;
        
        private const int MAX_BATCH_SIZE = 100;
        private const int BATCH_PROCESSING_SIZE = 10; // Process in smaller batches for better performance

        public BulkOperationService(
            IDocumentRepository documentRepository,
            IPermissionService permissionService,
            IDocumentService documentService,
            IFileStorageService fileStorageService,
            ILogger<BulkOperationService> logger)
        {
            _documentRepository = documentRepository;
            _permissionService = permissionService;
            _documentService = documentService;
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        public async Task<BulkOperationResult> ExecuteBulkDeleteAsync(IEnumerable<string> documentIds, string userId, bool force = false)
        {
            var stopwatch = Stopwatch.StartNew();
            var documentIdsList = documentIds.ToList();
            
            _logger.LogInformation("Starting bulk delete operation for {Count} documents by user {UserId}", 
                documentIdsList.Count, userId);

            var result = new BulkOperationResult
            {
                Operation = "delete",
                Results = new BulkOperationStats(),
                Details = new List<BulkOperationDetail>()
            };

            var details = new List<BulkOperationDetail>();

            try
            {
                // Get all documents in batch
                var documents = await _documentRepository.GetDocumentsByIdsAsync(documentIdsList);
                var documentsDict = documents.ToDictionary(d => d.Id, d => d);

                // Check which documents are referenced by active projects if not forcing
                var referencedDocuments = new HashSet<string>();
                if (!force)
                {
                    var referenced = await _documentRepository.GetDocumentsReferencedByActiveProjectsAsync(documentIdsList);
                    referencedDocuments = referenced.Select(d => d.Id).ToHashSet();
                }

                // Process documents in batches
                var batches = documentIdsList.Chunk(BATCH_PROCESSING_SIZE);
                
                foreach (var batch in batches)
                {
                    var batchTasks = batch.Select(async documentId =>
                    {
                        return await ProcessSingleDeleteAsync(documentId, userId, force, documentsDict, referencedDocuments);
                    });

                    var batchResults = await Task.WhenAll(batchTasks);
                    details.AddRange(batchResults);
                }

                // Calculate statistics
                result.Results.Processed = details.Count;
                result.Results.Successful = details.Count(d => d.Status == "success");
                result.Results.Failed = details.Count(d => d.Status == "error");
                result.Results.Skipped = details.Count(d => d.Status == "skipped");
                result.Success = result.Results.Failed == 0;
                result.Details = details;

                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
                result.CompletedAt = DateTime.UtcNow;

                _logger.LogInformation("Bulk delete operation completed. Processed: {Processed}, Successful: {Successful}, Failed: {Failed}, Skipped: {Skipped}", 
                    result.Results.Processed, result.Results.Successful, result.Results.Failed, result.Results.Skipped);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during bulk delete operation for user {UserId}", userId);
                
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
                result.CompletedAt = DateTime.UtcNow;
                result.Success = false;
                result.Details = details; // Return partial results if any were processed
                
                return result;
            }
        }

        public async Task<BulkOperationResult> ExecuteBulkUpdateAsync(IEnumerable<string> documentIds, BulkUpdateRequest updateRequest, string userId)
        {
            var stopwatch = Stopwatch.StartNew();
            var documentIdsList = documentIds.ToList();
            
            _logger.LogInformation("Starting bulk update operation for {Count} documents by user {UserId}", 
                documentIdsList.Count, userId);

            var result = new BulkOperationResult
            {
                Operation = "update",
                Results = new BulkOperationStats(),
                Details = new List<BulkOperationDetail>()
            };

            var details = new List<BulkOperationDetail>();

            try
            {
                // Get all documents in batch
                var documents = await _documentRepository.GetDocumentsByIdsAsync(documentIdsList);
                var documentsDict = documents.ToDictionary(d => d.Id, d => d);

                // Process documents in batches
                var batches = documentIdsList.Chunk(BATCH_PROCESSING_SIZE);
                
                foreach (var batch in batches)
                {
                    var batchTasks = batch.Select(async documentId =>
                    {
                        return await ProcessSingleUpdateAsync(documentId, updateRequest, userId, documentsDict);
                    });

                    var batchResults = await Task.WhenAll(batchTasks);
                    details.AddRange(batchResults);
                }

                // Calculate statistics
                result.Results.Processed = details.Count;
                result.Results.Successful = details.Count(d => d.Status == "success");
                result.Results.Failed = details.Count(d => d.Status == "error");
                result.Results.Skipped = details.Count(d => d.Status == "skipped");
                result.Success = result.Results.Failed == 0;
                result.Details = details;

                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
                result.CompletedAt = DateTime.UtcNow;

                _logger.LogInformation("Bulk update operation completed. Processed: {Processed}, Successful: {Successful}, Failed: {Failed}, Skipped: {Skipped}", 
                    result.Results.Processed, result.Results.Successful, result.Results.Failed, result.Results.Skipped);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during bulk update operation for user {UserId}", userId);
                
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
                result.CompletedAt = DateTime.UtcNow;
                result.Success = false;
                result.Details = details; // Return partial results if any were processed
                
                return result;
            }
        }

        public async Task<(bool IsValid, IEnumerable<string> Errors)> ValidateBulkOperationRequestAsync(BulkOperationRequest request)
        {
            var errors = new List<string>();

            // Validate operation type
            if (string.IsNullOrWhiteSpace(request.Operation))
            {
                errors.Add("Operation is required");
            }
            else if (request.Operation != "delete" && request.Operation != "update")
            {
                errors.Add("Operation must be either 'delete' or 'update'");
            }

            // Validate document IDs
            if (request.DocumentIds == null || !request.DocumentIds.Any())
            {
                errors.Add("At least one document ID is required");
            }
            else
            {
                var documentIdsList = request.DocumentIds.ToList();
                
                if (documentIdsList.Count > MAX_BATCH_SIZE)
                {
                    errors.Add($"Cannot process more than {MAX_BATCH_SIZE} documents in a single operation");
                }

                // Check for duplicate IDs
                var duplicates = documentIdsList.GroupBy(id => id)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);
                
                if (duplicates.Any())
                {
                    errors.Add($"Duplicate document IDs found: {string.Join(", ", duplicates)}");
                }

                // Validate ID format (assuming GUIDs)
                var invalidIds = documentIdsList.Where(id => string.IsNullOrWhiteSpace(id) || !Guid.TryParse(id, out _));
                if (invalidIds.Any())
                {
                    errors.Add($"Invalid document ID format: {string.Join(", ", invalidIds.Take(5))}");
                }
            }

            // Validate update request for update operations
            if (request.Operation == "update")
            {
                if (request.Updates == null)
                {
                    errors.Add("Updates are required for update operations");
                }
                else
                {
                    // Validate that at least one field is being updated
                    if (!request.Updates.Category.HasValue && string.IsNullOrWhiteSpace(request.Updates.Description))
                    {
                        errors.Add("At least one field (Category or Description) must be provided for update operations");
                    }

                    // Validate description length
                    if (!string.IsNullOrWhiteSpace(request.Updates.Description) && request.Updates.Description.Length > 1000)
                    {
                        errors.Add("Description cannot exceed 1000 characters");
                    }
                }
            }

            return (!errors.Any(), errors);
        }

        public int GetMaxBatchSize()
        {
            return MAX_BATCH_SIZE;
        }

        private async Task<BulkOperationDetail> ProcessSingleDeleteAsync(
            string documentId, 
            string userId, 
            bool force, 
            Dictionary<string, Document> documentsDict,
            HashSet<string> referencedDocuments)
        {
            try
            {
                // Check if document exists
                if (!documentsDict.TryGetValue(documentId, out var document))
                {
                    return new BulkOperationDetail
                    {
                        DocumentId = documentId,
                        Status = "error",
                        Message = "Document not found",
                        Error = new ErrorDetail
                        {
                            Code = "DOCUMENT_NOT_FOUND",
                            Message = "The specified document does not exist"
                        }
                    };
                }

                // Check permissions
                var canDelete = await _permissionService.CanDeleteDocumentAsync(documentId, userId);
                if (!canDelete)
                {
                    return new BulkOperationDetail
                    {
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        Status = "error",
                        Message = "Insufficient permissions to delete this document",
                        Error = new ErrorDetail
                        {
                            Code = "PERMISSION_DENIED",
                            Message = "User does not have permission to delete this document"
                        }
                    };
                }

                // Check if document is referenced by active projects
                if (!force && referencedDocuments.Contains(documentId))
                {
                    return new BulkOperationDetail
                    {
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        Status = "skipped",
                        Message = "Document is referenced by active projects and cannot be deleted without force flag"
                    };
                }

                // Perform deletion
                await _documentService.DeleteAsync(documentId);

                return new BulkOperationDetail
                {
                    DocumentId = documentId,
                    DocumentName = document.Name,
                    Status = "success",
                    Message = "Document deleted successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting document {DocumentId} for user {UserId}", documentId, userId);
                
                return new BulkOperationDetail
                {
                    DocumentId = documentId,
                    DocumentName = documentsDict.TryGetValue(documentId, out var doc) ? doc.Name : null,
                    Status = "error",
                    Message = "An error occurred while deleting the document",
                    Error = new ErrorDetail
                    {
                        Code = "DELETE_ERROR",
                        Message = ex.Message
                    }
                };
            }
        }

        private async Task<BulkOperationDetail> ProcessSingleUpdateAsync(
            string documentId, 
            BulkUpdateRequest updateRequest, 
            string userId, 
            Dictionary<string, Document> documentsDict)
        {
            try
            {
                // Check if document exists
                if (!documentsDict.TryGetValue(documentId, out var document))
                {
                    return new BulkOperationDetail
                    {
                        DocumentId = documentId,
                        Status = "error",
                        Message = "Document not found",
                        Error = new ErrorDetail
                        {
                            Code = "DOCUMENT_NOT_FOUND",
                            Message = "The specified document does not exist"
                        }
                    };
                }

                // Check permissions
                var canModify = await _permissionService.CanModifyDocumentAsync(documentId, userId);
                if (!canModify)
                {
                    return new BulkOperationDetail
                    {
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        Status = "error",
                        Message = "Insufficient permissions to modify this document",
                        Error = new ErrorDetail
                        {
                            Code = "PERMISSION_DENIED",
                            Message = "User does not have permission to modify this document"
                        }
                    };
                }

                // Apply updates
                var hasChanges = false;
                
                if (updateRequest.Category.HasValue && document.Category != updateRequest.Category.Value)
                {
                    document.Category = updateRequest.Category.Value;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(updateRequest.Description) && document.Description != updateRequest.Description)
                {
                    document.Description = updateRequest.Description;
                    hasChanges = true;
                }

                if (!hasChanges)
                {
                    return new BulkOperationDetail
                    {
                        DocumentId = documentId,
                        DocumentName = document.Name,
                        Status = "skipped",
                        Message = "No changes needed - document already has the specified values"
                    };
                }

                // Update the document
                document.UpdatedAt = DateTime.UtcNow;
                await _documentRepository.UpdateAsync(document);

                return new BulkOperationDetail
                {
                    DocumentId = documentId,
                    DocumentName = document.Name,
                    Status = "success",
                    Message = "Document updated successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document {DocumentId} for user {UserId}", documentId, userId);
                
                return new BulkOperationDetail
                {
                    DocumentId = documentId,
                    DocumentName = documentsDict.TryGetValue(documentId, out var doc) ? doc.Name : null,
                    Status = "error",
                    Message = "An error occurred while updating the document",
                    Error = new ErrorDetail
                    {
                        Code = "UPDATE_ERROR",
                        Message = ex.Message
                    }
                };
            }
        }
    }
}