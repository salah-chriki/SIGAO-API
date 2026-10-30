using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IDocumentValidationService _validationService;
        private readonly ILogger<DocumentService> _logger;

        public DocumentService(
            IDocumentRepository documentRepository, 
            IDocumentValidationService validationService,
            ILogger<DocumentService> logger)
        {
            _documentRepository = documentRepository;
            _validationService = validationService;
            _logger = logger;
        }

        public async Task<Document> CreateDocumentAsync(CreateDocumentRequest request)
        {
            // Validate the request first (before logging to avoid null reference)
            await ValidateDocumentRequestAsync(request);
            
            _logger.LogInformation("Creating document with name: {DocumentName} for DAO: {DaoId} by user: {UploadedBy}", 
                request.Name, request.DaoId, request.UploadedBy);
            
            try
            {
                var document = new Document
                {
                    Name = request.Name,
                    Url = request.Url,
                    Size = request.Size,
                    Category = request.Category,
                    Type = request.Type,
                    DocumentableId = request.DaoId,
                    DocumentableType = nameof(Dao), // Using polymorphic pattern with DocumentableType = "Dao"
                    UploadedBy = request.UploadedBy // Capture document ownership
                };

                // Perform comprehensive validation using the validation service
                var validationResult = await _validationService.ValidateDocumentAsync(document);
                if (!validationResult.IsValid)
                {
                    var errorMessage = $"Document validation failed: {validationResult.GetErrorsAsString()}";
                    _logger.LogWarning("Document validation failed for {DocumentName}: {ValidationErrors}", 
                        request.Name, validationResult.GetErrorsAsString());
                    throw new ArgumentException(errorMessage);
                }

                var createdDocument = await _documentRepository.AddAsync(document);
                _logger.LogInformation("Successfully created document with ID: {DocumentId} for DAO: {DaoId} by user: {UploadedBy}", 
                    createdDocument.Id, request.DaoId, request.UploadedBy);
                
                return createdDocument;
            }
            catch (ArgumentException)
            {
                // Re-throw validation errors without wrapping
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating document for DAO: {DaoId}", request.DaoId);
                throw new InvalidOperationException($"Failed to create document '{request.Name}' for DAO '{request.DaoId}'", ex);
            }
        }

        public async Task<IEnumerable<Document>> CreateDocumentsAsync(IEnumerable<CreateDocumentRequest> requests)
        {
            if (requests == null)
            {
                throw new ArgumentNullException(nameof(requests));
            }

            var requestList = requests.ToList();
            _logger.LogInformation("Creating {DocumentCount} documents", requestList.Count);
            
            if (!requestList.Any())
            {
                _logger.LogInformation("No documents to create, returning empty collection");
                return Enumerable.Empty<Document>();
            }

            var createdDocuments = new List<Document>();
            
            try
            {
                foreach (var (request, index) in requestList.Select((req, idx) => (req, idx)))
                {
                    try
                    {
                        var document = await CreateDocumentAsync(request);
                        createdDocuments.Add(document);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to create document at index {Index}: {DocumentName}", index, request?.Name ?? "Unknown");
                        throw new InvalidOperationException($"Failed to create document at index {index}: {ex.Message}", ex);
                    }
                }
                
                _logger.LogInformation("Successfully created {DocumentCount} documents", createdDocuments.Count);
                return createdDocuments;
            }
            catch (Exception ex) when (!(ex is InvalidOperationException))
            {
                _logger.LogError(ex, "Unexpected error occurred while creating multiple documents");
                throw new InvalidOperationException("Failed to create multiple documents", ex);
            }
        }

        public async Task<Document?> GetByIdAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Document ID cannot be null or empty", nameof(id));
            }

            _logger.LogInformation("Retrieving document with ID: {DocumentId}", id);
            
            try
            {
                var document = await _documentRepository.GetByIdAsync(id);
                if (document == null)
                {
                    _logger.LogWarning("Document with ID: {DocumentId} not found", id);
                }
                else
                {
                    _logger.LogDebug("Successfully retrieved document: {DocumentId} - {DocumentName}", document.Id, document.Name);
                }
                
                return document;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving document with ID: {DocumentId}", id);
                throw new InvalidOperationException($"Failed to retrieve document with ID '{id}'", ex);
            }
        }

        public async Task<IEnumerable<Document>> GetByDaoIdAsync(string daoId)
        {
            if (string.IsNullOrWhiteSpace(daoId))
            {
                throw new ArgumentException("DAO ID cannot be null or empty", nameof(daoId));
            }

            _logger.LogInformation("Retrieving documents for DAO: {DaoId}", daoId);
            
            try
            {
                // Use the new polymorphic repository method for Dao documents
                var documents = await _documentRepository.GetDaoDocumentsAsync(daoId);
                var documentList = documents.ToList();
                
                _logger.LogInformation("Retrieved {DocumentCount} documents for DAO: {DaoId}", documentList.Count, daoId);
                
                return documentList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving documents for DAO: {DaoId}", daoId);
                throw new InvalidOperationException($"Failed to retrieve documents for DAO '{daoId}'", ex);
            }
        }

        public async Task DeleteAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Document ID cannot be null or empty", nameof(id));
            }

            _logger.LogInformation("Attempting to delete document with ID: {DocumentId}", id);
            
            try
            {
                // Get document details for logging before deletion
                var document = await _documentRepository.GetByIdAsync(id);
                if (document == null)
                {
                    _logger.LogWarning("Document with ID: {DocumentId} not found for deletion", id);
                    throw new KeyNotFoundException($"Document with ID '{id}' not found");
                }

                _logger.LogInformation("Deleting document: {DocumentName} (ID: {DocumentId}) associated with {DocumentableType}: {DocumentableId}", 
                    document.Name, id, document.DocumentableType, document.DocumentableId);

                await _documentRepository.DeleteAsync(id);
                
                _logger.LogInformation("Successfully deleted document: {DocumentName} (ID: {DocumentId})", document.Name, id);
            }
            catch (KeyNotFoundException)
            {
                // Re-throw KeyNotFoundException without wrapping
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting document with ID: {DocumentId}", id);
                throw new InvalidOperationException($"Failed to delete document with ID '{id}'", ex);
            }
        }

        public async Task<bool> ExistsAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Document ID cannot be null or empty", nameof(id));
            }

            try
            {
                return await _documentRepository.ExistsAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while checking existence of document with ID: {DocumentId}", id);
                throw new InvalidOperationException($"Failed to check existence of document with ID '{id}'", ex);
            }
        }

        /// <summary>
        /// Gets documents associated with a specific entity using polymorphic pattern
        /// </summary>
        /// <param name="entityId">The ID of the entity</param>
        /// <param name="entityType">The type of the entity (e.g., "Dao", "Project")</param>
        /// <returns>Collection of documents associated with the entity</returns>
        public async Task<IEnumerable<Document>> GetDocumentsByEntityAsync(string entityId, string entityType)
        {
            if (string.IsNullOrWhiteSpace(entityId))
            {
                throw new ArgumentException("Entity ID cannot be null or empty", nameof(entityId));
            }

            if (string.IsNullOrWhiteSpace(entityType))
            {
                throw new ArgumentException("Entity type cannot be null or empty", nameof(entityType));
            }

            _logger.LogInformation("Retrieving documents for entity: {EntityType} with ID: {EntityId}", entityType, entityId);
            
            try
            {
                var documents = await _documentRepository.GetByDocumentableAsync(entityId, entityType);
                var documentList = documents.ToList();
                
                _logger.LogInformation("Retrieved {DocumentCount} documents for {EntityType}: {EntityId}", 
                    documentList.Count, entityType, entityId);
                
                return documentList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving documents for {EntityType}: {EntityId}", entityType, entityId);
                throw new InvalidOperationException($"Failed to retrieve documents for {entityType} '{entityId}'", ex);
            }
        }

        /// <summary>
        /// Gets documents associated with a Dao entity (using project ID)
        /// </summary>
        /// <param name="projectId">The project ID that the Dao belongs to</param>
        /// <returns>Collection of Dao documents</returns>
        public async Task<IEnumerable<Document>> GetDaoDocumentsAsync(string projectId)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException("Project ID cannot be null or empty", nameof(projectId));
            }

            _logger.LogInformation("Retrieving Dao documents for project: {ProjectId}", projectId);

            try
            {
                var documents = await _documentRepository.GetDaoDocumentsAsync(projectId);
                var documentList = documents.ToList();

                _logger.LogInformation("Retrieved {DocumentCount} Dao documents for project: {ProjectId}",
                    documentList.Count, projectId);

                return documentList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving Dao documents for project: {ProjectId}", projectId);
                throw new InvalidOperationException($"Failed to retrieve Dao documents for project '{projectId}'", ex);
            }
        }

        /// <summary>
        /// Gets the count of documents associated with a Dao entity (using project ID)
        /// </summary>
        /// <param name="projectId">The project ID that the Dao belongs to</param>
        /// <returns>Count of Dao documents</returns>
        public async Task<int> GetDaoDocumentCountAsync(string projectId)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException("Project ID cannot be null or empty", nameof(projectId));
            }

            _logger.LogInformation("Retrieving Dao document count for project: {ProjectId}", projectId);

            try
            {
                var count = await _documentRepository.GetDaoDocumentCountAsync(projectId);

                _logger.LogInformation("Retrieved {DocumentCount} Dao documents for project: {ProjectId}",
                    count, projectId);

                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving Dao document count for project: {ProjectId}", projectId);
                throw new InvalidOperationException($"Failed to retrieve Dao document count for project '{projectId}'", ex);
            }
        }

        /// <summary>
        /// Gets Dao document counts for many projects in one query; projects without documents are absent
        /// </summary>
        public async Task<Dictionary<string, int>> GetDaoDocumentCountsAsync(IEnumerable<string> projectIds)
        {
            var counts = await _documentRepository.GetDaoDocumentCountsAsync(projectIds);
            _logger.LogInformation("Retrieved Dao document counts for {ProjectCount} projects", counts.Count);
            return counts;
        }

        /// <summary>
        /// Gets documents directly associated with a Project entity
        /// </summary>
        /// <param name="projectId">The project ID</param>
        /// <returns>Collection of Project documents</returns>
        public async Task<IEnumerable<Document>> GetProjectDocumentsAsync(string projectId)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException("Project ID cannot be null or empty", nameof(projectId));
            }

            _logger.LogInformation("Retrieving Project documents for project: {ProjectId}", projectId);
            
            try
            {
                var documents = await _documentRepository.GetProjectDocumentsAsync(projectId);
                var documentList = documents.ToList();
                
                _logger.LogInformation("Retrieved {DocumentCount} Project documents for project: {ProjectId}", 
                    documentList.Count, projectId);
                
                return documentList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving Project documents for project: {ProjectId}", projectId);
                throw new InvalidOperationException($"Failed to retrieve Project documents for project '{projectId}'", ex);
            }
        }

        /// <summary>
        /// Creates a document with explicit DocumentableType and DocumentableId
        /// </summary>
        /// <param name="name">Document name</param>
        /// <param name="url">Document URL</param>
        /// <param name="size">Document size in bytes</param>
        /// <param name="category">Document category</param>
        /// <param name="type">Document MIME type</param>
        /// <param name="documentableId">ID of the entity this document belongs to</param>
        /// <param name="documentableType">Type of the entity this document belongs to</param>
        /// <param name="uploadedBy">ID of the user uploading the document</param>
        /// <returns>Created document</returns>
        public async Task<Document> CreateDocumentAsync(string name, string url, long size, DocumentCategory category, 
            string? type, string documentableId, string documentableType, string uploadedBy)
        {
            if (string.IsNullOrWhiteSpace(uploadedBy))
            {
                throw new ArgumentException("UploadedBy user ID cannot be null or empty", nameof(uploadedBy));
            }

            _logger.LogInformation("Creating document with name: {DocumentName} for {DocumentableType}: {DocumentableId} by user: {UploadedBy}", 
                name, documentableType, documentableId, uploadedBy);
            
            try
            {
                var document = new Document
                {
                    Name = name,
                    Url = url,
                    Size = size,
                    Category = category,
                    Type = type,
                    DocumentableId = documentableId,
                    DocumentableType = documentableType,
                    UploadedBy = uploadedBy // Capture document ownership
                };

                // Perform comprehensive validation using the validation service
                var validationResult = await _validationService.ValidateDocumentAsync(document);
                if (!validationResult.IsValid)
                {
                    var errorMessage = $"Document validation failed: {validationResult.GetErrorsAsString()}";
                    _logger.LogWarning("Document validation failed for {DocumentName}: {ValidationErrors}", 
                        name, validationResult.GetErrorsAsString());
                    throw new ArgumentException(errorMessage);
                }

                var createdDocument = await _documentRepository.AddAsync(document);
                _logger.LogInformation("Successfully created document with ID: {DocumentId} for {DocumentableType}: {DocumentableId} by user: {UploadedBy}", 
                    createdDocument.Id, documentableType, documentableId, uploadedBy);
                
                return createdDocument;
            }
            catch (ArgumentException)
            {
                // Re-throw validation errors without wrapping
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating document for {DocumentableType}: {DocumentableId}", 
                    documentableType, documentableId);
                throw new InvalidOperationException($"Failed to create document '{name}' for {documentableType} '{documentableId}'", ex);
            }
        }

        /// <summary>
        /// Updates an existing document with validation
        /// </summary>
        /// <param name="documentId">ID of the document to update</param>
        /// <param name="name">New document name</param>
        /// <param name="url">New document URL</param>
        /// <param name="size">New document size</param>
        /// <param name="category">New document category</param>
        /// <param name="type">New document MIME type</param>
        /// <returns>Updated document</returns>
        public async Task<Document> UpdateDocumentAsync(string documentId, string name, string url, long size, 
            DocumentCategory category, string? type)
        {
            if (string.IsNullOrWhiteSpace(documentId))
            {
                throw new ArgumentException("Document ID cannot be null or empty", nameof(documentId));
            }

            _logger.LogInformation("Updating document with ID: {DocumentId}", documentId);
            
            try
            {
                // Get existing document
                var existingDocument = await _documentRepository.GetByIdAsync(documentId);
                if (existingDocument == null)
                {
                    _logger.LogWarning("Document with ID: {DocumentId} not found for update", documentId);
                    throw new KeyNotFoundException($"Document with ID '{documentId}' not found");
                }

                // Store original ownership to prevent manipulation
                var originalUploadedBy = existingDocument.UploadedBy;

                // Update properties (excluding ownership)
                existingDocument.Name = name;
                existingDocument.Url = url;
                existingDocument.Size = size;
                existingDocument.Category = category;
                existingDocument.Type = type;
                existingDocument.UpdatedAt = DateTime.UtcNow;
                
                // Ensure ownership cannot be modified during update
                existingDocument.UploadedBy = originalUploadedBy;

                // Validate updated document
                var validationResult = await _validationService.ValidateDocumentAsync(existingDocument);
                if (!validationResult.IsValid)
                {
                    var errorMessage = $"Document validation failed: {validationResult.GetErrorsAsString()}";
                    _logger.LogWarning("Document update validation failed for {DocumentId}: {ValidationErrors}", 
                        documentId, validationResult.GetErrorsAsString());
                    throw new ArgumentException(errorMessage);
                }

                await _documentRepository.UpdateAsync(existingDocument);
                _logger.LogInformation("Successfully updated document with ID: {DocumentId} (ownership preserved: {UploadedBy})", 
                    documentId, originalUploadedBy ?? "null");
                
                return existingDocument;
            }
            catch (KeyNotFoundException)
            {
                // Re-throw KeyNotFoundException without wrapping
                throw;
            }
            catch (ArgumentException)
            {
                // Re-throw validation errors without wrapping
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating document with ID: {DocumentId}", documentId);
                throw new InvalidOperationException($"Failed to update document with ID '{documentId}'", ex);
            }
        }

        /// <summary>
        /// Validates a document request with comprehensive error checking
        /// </summary>
        private async Task ValidateDocumentRequestAsync(CreateDocumentRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var validationErrors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                validationErrors.Add("Document name is required");
            }
            else if (request.Name.Length > 255)
            {
                validationErrors.Add("Document name cannot exceed 255 characters");
            }

            if (string.IsNullOrWhiteSpace(request.DaoId))
            {
                validationErrors.Add("DAO ID is required");
            }

            if (request.Size <= 0)
            {
                validationErrors.Add("Document size must be greater than zero");
            }

            if (string.IsNullOrWhiteSpace(request.Type))
            {
                validationErrors.Add("Document type (MIME type) is required");
            }

            if (!Enum.IsDefined(typeof(DocumentCategory), request.Category))
            {
                validationErrors.Add($"Invalid document category: {request.Category}");
            }

            // Validate ownership information
            if (string.IsNullOrWhiteSpace(request.UploadedBy))
            {
                validationErrors.Add("UploadedBy user ID is required");
            }
            else if (request.UploadedBy.Length > 450)
            {
                validationErrors.Add("UploadedBy user ID cannot exceed 450 characters");
            }

            // Validate that the DAO (project) exists
            if (!string.IsNullOrWhiteSpace(request.DaoId))
            {
                var daoExists = await _validationService.DocumentableEntityExistsAsync(request.DaoId, nameof(Dao));
                if (!daoExists)
                {
                    validationErrors.Add($"Referenced DAO with ID '{request.DaoId}' does not exist");
                }
            }

            if (validationErrors.Any())
            {
                var errorMessage = $"Document validation failed: {string.Join("; ", validationErrors)}";
                _logger.LogWarning("Document validation failed for {DocumentName}: {ValidationErrors}", 
                    request.Name ?? "Unknown", string.Join(", ", validationErrors));
                throw new ArgumentException(errorMessage);
            }
        }
    }
}
