using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Services;

namespace sigao.api.Examples
{
    /// <summary>
    /// Example demonstrating the enhanced Document validation and error handling
    /// </summary>
    public class DocumentValidationUsage
    {
        private readonly IDocumentService _documentService;
        private readonly IDocumentValidationService _validationService;

        public DocumentValidationUsage(
            IDocumentService documentService,
            IDocumentValidationService validationService
        )
        {
            _documentService = documentService;
            _validationService = validationService;
        }

        /// <summary>
        /// Example of creating a document with validation
        /// </summary>
        public async Task<Document> CreateDocumentWithValidationExample()
        {
            try
            {
                // Create a document using the traditional DTO approach
                var request = new CreateDocumentRequest
                {
                    Name = "Project Specification.pdf",
                    Url = "https://storage.example.com/docs/spec.pdf",
                    Size = 2048000, // 2MB
                    Category = DocumentCategory.SpecificationsFonctionnelles,
                    Type = "application/pdf",
                    DaoId = "project-123", // This will be validated to ensure the project exists
                    UploadedBy = "user-123" // ID of the user uploading the document
                };

                // The service will automatically validate:
                // 1. Basic request properties (name, size, etc.)
                // 2. That the DAO (project) exists in the database
                // 3. That the document properties are valid
                var document = await _documentService.CreateDocumentAsync(request);

                return document;
            }
            catch (ArgumentException ex)
            {
                // Handle validation errors
                Console.WriteLine($"Validation failed: {ex.Message}");
                throw;
            }
            catch (InvalidOperationException ex)
            {
                // Handle database or other operational errors
                Console.WriteLine($"Operation failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Example of creating a document with explicit polymorphic parameters
        /// </summary>
        public async Task<Document> CreatePolymorphicDocumentExample()
        {
            try
            {
                // Create a document directly associated with a Project entity
                var document = await _documentService.CreateDocumentAsync(
                    name: "Contract Document.pdf",
                    url: "https://storage.example.com/contracts/contract-456.pdf",
                    size: 1024000,
                    category: DocumentCategory.Contrat,
                    type: "application/pdf",
                    documentableId: "project-456",
                    documentableType: "Project", // This will be validated as a valid entity type
                    uploadedBy: "user-123" // ID of the user uploading the document
                );

                return document;
            }
            catch (ArgumentException ex)
            {
                // Handle validation errors - could include:
                // - Invalid DocumentableType (not in the allowed list)
                // - Referenced entity doesn't exist
                // - Invalid document properties
                Console.WriteLine($"Validation failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Example of manual document validation before creation
        /// </summary>
        public async Task<bool> ValidateDocumentBeforeCreationExample()
        {
            var document = new Document
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Autre,
                Type = "application/pdf",
                DocumentableId = "user-789",
                DocumentableType = "User",
            };

            // Perform validation manually
            var validationResult = await _validationService.ValidateDocumentAsync(document);

            if (!validationResult.IsValid)
            {
                Console.WriteLine("Document validation failed:");
                foreach (var error in validationResult.Errors)
                {
                    Console.WriteLine($"- {error}");
                }
                return false;
            }

            Console.WriteLine("Document validation passed!");
            return true;
        }

        /// <summary>
        /// Example of checking valid documentable types
        /// </summary>
        public void ShowValidDocumentableTypesExample()
        {
            var validTypes = _validationService.GetValidDocumentableTypes();

            Console.WriteLine("Valid DocumentableTypes:");
            foreach (var type in validTypes)
            {
                Console.WriteLine($"- {type}");
            }

            // Output will be:
            // - Dao
            // - Project
            // - User
            // - ProjectMaster
            // - Notification
        }

        /// <summary>
        /// Example of updating a document with validation
        /// </summary>
        public async Task<Document> UpdateDocumentWithValidationExample()
        {
            try
            {
                var updatedDocument = await _documentService.UpdateDocumentAsync(
                    documentId: "doc-123",
                    name: "Updated Document Name.pdf",
                    url: "https://storage.example.com/updated-doc.pdf",
                    size: 3072000, // 3MB
                    category: DocumentCategory.CahierClausesTechniquesParticulieres,
                    type: "application/pdf"
                );

                return updatedDocument;
            }
            catch (KeyNotFoundException ex)
            {
                Console.WriteLine($"Document not found: {ex.Message}");
                throw;
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Update validation failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Example of safe document deletion with enhanced logging
        /// </summary>
        public async Task DeleteDocumentSafelyExample()
        {
            try
            {
                await _documentService.DeleteAsync("doc-456");
                Console.WriteLine("Document deleted successfully");
            }
            catch (KeyNotFoundException ex)
            {
                Console.WriteLine($"Document not found for deletion: {ex.Message}");
                // Handle case where document doesn't exist
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Failed to delete document: {ex.Message}");
                // Handle database or other operational errors
            }
        }

        /// <summary>
        /// Example of checking if an entity can have documents
        /// </summary>
        public async Task<bool> CheckEntityCanHaveDocumentsExample()
        {
            // Check if a specific entity type is valid for documents
            var isValidType = _validationService.IsValidDocumentableType("Project");
            Console.WriteLine($"Can Project entities have documents? {isValidType}");

            // Check if a specific entity exists and can have documents
            var entityExists = await _validationService.DocumentableEntityExistsAsync(
                "project-123",
                "Project"
            );
            Console.WriteLine($"Does project-123 exist? {entityExists}");

            return isValidType && entityExists;
        }
    }
}
