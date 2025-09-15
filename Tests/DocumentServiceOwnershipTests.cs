using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace sigao.api.Tests
{
    public class DocumentServiceOwnershipTests
    {
        private readonly Mock<IDocumentRepository> _mockDocumentRepository;
        private readonly Mock<IDocumentValidationService> _mockValidationService;
        private readonly Mock<ILogger<DocumentService>> _mockLogger;
        private readonly DocumentService _documentService;

        public DocumentServiceOwnershipTests()
        {
            _mockDocumentRepository = new Mock<IDocumentRepository>();
            _mockValidationService = new Mock<IDocumentValidationService>();
            _mockLogger = new Mock<ILogger<DocumentService>>();

            _documentService = new DocumentService(
                _mockDocumentRepository.Object,
                _mockValidationService.Object,
                _mockLogger.Object
            );
        }

        #region Ownership Assignment During Document Creation Tests

        [Fact]
        public async Task CreateDocumentAsync_WithValidRequest_ShouldAssignOwnership()
        {
            // Arrange
            var userId = "user123";
            var request = new CreateDocumentRequest
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = userId
            };

            var expectedDocument = new Document
            {
                Id = "doc123",
                Name = request.Name,
                Url = request.Url,
                Size = request.Size,
                Category = request.Category,
                Type = request.Type,
                DocumentableId = request.DaoId,
                DocumentableType = nameof(Dao),
                UploadedBy = userId
            };

            _mockValidationService.Setup(v => v.DocumentableEntityExistsAsync(request.DaoId, nameof(Dao)))
                .ReturnsAsync(true);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.Setup(r => r.AddAsync(It.IsAny<Document>()))
                .ReturnsAsync(expectedDocument);

            // Act
            var result = await _documentService.CreateDocumentAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result.UploadedBy);
            
            _mockDocumentRepository.Verify(r => r.AddAsync(It.Is<Document>(d => 
                d.UploadedBy == userId &&
                d.Name == request.Name &&
                d.DocumentableType == nameof(Dao))), Times.Once);
        }
       
 [Fact]
        public async Task CreateDocumentAsync_WithParameterOverload_ShouldAssignOwnership()
        {
            // Arrange
            var userId = "user456";
            var name = "Parameter Test Document";
            var url = "https://example.com/param-doc.pdf";
            var size = 2048L;
            var category = DocumentCategory.PlansTechniques;
            var type = "application/pdf";
            var documentableId = "project789";
            var documentableType = "Project";

            var expectedDocument = new Document
            {
                Id = "doc456",
                Name = name,
                Url = url,
                Size = size,
                Category = category,
                Type = type,
                DocumentableId = documentableId,
                DocumentableType = documentableType,
                UploadedBy = userId
            };

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.Setup(r => r.AddAsync(It.IsAny<Document>()))
                .ReturnsAsync(expectedDocument);

            // Act
            var result = await _documentService.CreateDocumentAsync(
                name, url, size, category, type, documentableId, documentableType, userId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result.UploadedBy);
            Assert.Equal(name, result.Name);
            Assert.Equal(documentableType, result.DocumentableType);
            
            _mockDocumentRepository.Verify(r => r.AddAsync(It.Is<Document>(d => 
                d.UploadedBy == userId &&
                d.Name == name &&
                d.DocumentableId == documentableId &&
                d.DocumentableType == documentableType)), Times.Once);
        }

        [Fact]
        public async Task CreateDocumentsAsync_WithMultipleRequests_ShouldAssignOwnershipToAll()
        {
            // Arrange
            var userId1 = "user111";
            var userId2 = "user222";
            
            var requests = new List<CreateDocumentRequest>
            {
                new CreateDocumentRequest
                {
                    Name = "Document 1",
                    Url = "https://example.com/doc1.pdf",
                    Size = 1024,
                    Category = DocumentCategory.Contrat,
                    Type = "application/pdf",
                    DaoId = "dao123",
                    UploadedBy = userId1
                },
                new CreateDocumentRequest
                {
                    Name = "Document 2",
                    Url = "https://example.com/doc2.pdf",
                    Size = 2048,
                    Category = DocumentCategory.PlansTechniques,
                    Type = "application/pdf",
                    DaoId = "dao123",
                    UploadedBy = userId2
                }
            };

            _mockValidationService.Setup(v => v.DocumentableEntityExistsAsync("dao123", nameof(Dao)))
                .ReturnsAsync(true);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.SetupSequence(r => r.AddAsync(It.IsAny<Document>()))
                .ReturnsAsync(new Document { Id = "doc1", UploadedBy = userId1, Name = "Document 1" })
                .ReturnsAsync(new Document { Id = "doc2", UploadedBy = userId2, Name = "Document 2" });

            // Act
            var results = await _documentService.CreateDocumentsAsync(requests);

            // Assert
            var resultList = results.ToList();
            Assert.Equal(2, resultList.Count);
            Assert.Equal(userId1, resultList[0].UploadedBy);
            Assert.Equal(userId2, resultList[1].UploadedBy);
            
            _mockDocumentRepository.Verify(r => r.AddAsync(It.Is<Document>(d => d.UploadedBy == userId1)), Times.Once);
            _mockDocumentRepository.Verify(r => r.AddAsync(It.Is<Document>(d => d.UploadedBy == userId2)), Times.Once);
        }

        #endregion

        #region Ownership Preservation During Updates Tests

        [Fact]
        public async Task UpdateDocumentAsync_ShouldPreserveOriginalOwnership()
        {
            // Arrange
            var documentId = "doc123";
            var originalUserId = "originalUser";
            var existingDocument = new Document
            {
                Id = documentId,
                Name = "Original Document",
                Url = "https://example.com/original.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                UploadedBy = originalUserId,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            var updatedName = "Updated Document";
            var updatedUrl = "https://example.com/updated.pdf";
            var updatedSize = 2048L;
            var updatedCategory = DocumentCategory.PlansTechniques;
            var updatedType = "application/pdf";

            _mockDocumentRepository.Setup(r => r.GetByIdAsync(documentId))
                .ReturnsAsync(existingDocument);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.Setup(r => r.UpdateAsync(It.IsAny<Document>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _documentService.UpdateDocumentAsync(
                documentId, updatedName, updatedUrl, updatedSize, updatedCategory, updatedType);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(originalUserId, result.UploadedBy); // Ownership should be preserved
            Assert.Equal(updatedName, result.Name);
            Assert.Equal(updatedUrl, result.Url);
            Assert.Equal(updatedSize, result.Size);
            Assert.Equal(updatedCategory, result.Category);
            Assert.Equal(updatedType, result.Type);
            
            _mockDocumentRepository.Verify(r => r.UpdateAsync(It.Is<Document>(d => 
                d.UploadedBy == originalUserId &&
                d.Name == updatedName &&
                d.Id == documentId)), Times.Once);
        } 
       [Fact]
        public async Task UpdateDocumentAsync_WithNullOriginalOwnership_ShouldPreserveNull()
        {
            // Arrange
            var documentId = "doc456";
            var existingDocument = new Document
            {
                Id = documentId,
                Name = "Orphaned Document",
                Url = "https://example.com/orphaned.pdf",
                Size = 1024,
                Category = DocumentCategory.Autre,
                Type = "application/pdf",
                UploadedBy = null, // Orphaned document
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            _mockDocumentRepository.Setup(r => r.GetByIdAsync(documentId))
                .ReturnsAsync(existingDocument);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.Setup(r => r.UpdateAsync(It.IsAny<Document>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _documentService.UpdateDocumentAsync(
                documentId, "Updated Orphaned", "https://example.com/updated-orphaned.pdf", 
                2048, DocumentCategory.Contrat, "application/pdf");

            // Assert
            Assert.NotNull(result);
            Assert.Null(result.UploadedBy); // Null ownership should be preserved
            Assert.Equal("Updated Orphaned", result.Name);
            
            _mockDocumentRepository.Verify(r => r.UpdateAsync(It.Is<Document>(d => 
                d.UploadedBy == null &&
                d.Name == "Updated Orphaned")), Times.Once);
        }

        #endregion

        #region Ownership Data Integrity Validation Tests

        [Fact]
        public async Task CreateDocumentAsync_WithNullUploadedBy_ShouldThrowArgumentException()
        {
            // Arrange
            var request = new CreateDocumentRequest
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = null! // Invalid - null ownership
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(request));

            Assert.Contains("UploadedBy user ID is required", exception.Message);
        }

        [Fact]
        public async Task CreateDocumentAsync_WithEmptyUploadedBy_ShouldThrowArgumentException()
        {
            // Arrange
            var request = new CreateDocumentRequest
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = "" // Invalid - empty ownership
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(request));

            Assert.Contains("UploadedBy user ID is required", exception.Message);
        }       
 [Fact]
        public async Task CreateDocumentAsync_WithWhitespaceUploadedBy_ShouldThrowArgumentException()
        {
            // Arrange
            var request = new CreateDocumentRequest
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = "   " // Invalid - whitespace only
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(request));

            Assert.Contains("UploadedBy user ID is required", exception.Message);
        }

        [Fact]
        public async Task CreateDocumentAsync_WithTooLongUploadedBy_ShouldThrowArgumentException()
        {
            // Arrange
            var longUserId = new string('a', 451); // Exceeds 450 character limit
            var request = new CreateDocumentRequest
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = longUserId
            };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(request));

            Assert.Contains("UploadedBy user ID cannot exceed 450 characters", exception.Message);
        }

        [Fact]
        public async Task CreateDocumentAsync_ParameterOverload_WithNullUploadedBy_ShouldThrowArgumentException()
        {
            // Arrange & Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(
                    "Test Document",
                    "https://example.com/doc.pdf",
                    1024,
                    DocumentCategory.Contrat,
                    "application/pdf",
                    "dao123",
                    "Dao",
                    null! // Invalid - null ownership
                ));

            Assert.Contains("UploadedBy user ID cannot be null or empty", exception.Message);
        }

        [Fact]
        public async Task CreateDocumentAsync_ParameterOverload_WithEmptyUploadedBy_ShouldThrowArgumentException()
        {
            // Arrange & Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(
                    "Test Document",
                    "https://example.com/doc.pdf",
                    1024,
                    DocumentCategory.Contrat,
                    "application/pdf",
                    "dao123",
                    "Dao",
                    "" // Invalid - empty ownership
                ));

            Assert.Contains("UploadedBy user ID cannot be null or empty", exception.Message);
        }    
    [Fact]
        public async Task CreateDocumentAsync_WithValidOwnership_ShouldPassValidation()
        {
            // Arrange
            var userId = "validUser123";
            var request = new CreateDocumentRequest
            {
                Name = "Valid Document",
                Url = "https://example.com/valid.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = userId
            };

            var expectedDocument = new Document
            {
                Id = "doc123",
                UploadedBy = userId
            };

            _mockValidationService.Setup(v => v.DocumentableEntityExistsAsync("dao123", nameof(Dao)))
                .ReturnsAsync(true);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.Setup(r => r.AddAsync(It.IsAny<Document>()))
                .ReturnsAsync(expectedDocument);

            // Act
            var result = await _documentService.CreateDocumentAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result.UploadedBy);
            
            // Verify that validation was called with correct ownership
            _mockValidationService.Verify(v => v.ValidateDocumentAsync(It.Is<Document>(d => 
                d.UploadedBy == userId)), Times.Once);
        }

        [Fact]
        public async Task UpdateDocumentAsync_ShouldNotAllowOwnershipModification()
        {
            // Arrange
            var documentId = "doc123";
            var originalUserId = "originalUser";
            var existingDocument = new Document
            {
                Id = documentId,
                Name = "Original Document",
                Url = "https://example.com/original.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                UploadedBy = originalUserId,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            _mockDocumentRepository.Setup(r => r.GetByIdAsync(documentId))
                .ReturnsAsync(existingDocument);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(new DocumentValidationResult());

            _mockDocumentRepository.Setup(r => r.UpdateAsync(It.IsAny<Document>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _documentService.UpdateDocumentAsync(
                documentId, "Updated Document", "https://example.com/updated.pdf", 
                2048, DocumentCategory.PlansTechniques, "application/pdf");

            // Assert - Ownership should remain unchanged regardless of any potential manipulation
            Assert.Equal(originalUserId, result.UploadedBy);
            
            // Verify the repository was called with the original ownership intact
            _mockDocumentRepository.Verify(r => r.UpdateAsync(It.Is<Document>(d => 
                d.UploadedBy == originalUserId)), Times.Once);
        }

        #endregion

        #region Edge Cases and Error Handling

        [Fact]
        public async Task CreateDocumentAsync_WithValidationFailure_ShouldNotCreateDocument()
        {
            // Arrange
            var request = new CreateDocumentRequest
            {
                Name = "Test Document",
                Url = "https://example.com/doc.pdf",
                Size = 1024,
                Category = DocumentCategory.Contrat,
                Type = "application/pdf",
                DaoId = "dao123",
                UploadedBy = "user123"
            };

            var validationResult = new DocumentValidationResult();
            validationResult.AddError("Document validation failed");

            _mockValidationService.Setup(v => v.DocumentableEntityExistsAsync("dao123", nameof(Dao)))
                .ReturnsAsync(true);

            _mockValidationService.Setup(v => v.ValidateDocumentAsync(It.IsAny<Document>()))
                .ReturnsAsync(validationResult);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _documentService.CreateDocumentAsync(request));

            Assert.Contains("Document validation failed", exception.Message);
            
            // Verify repository was not called
            _mockDocumentRepository.Verify(r => r.AddAsync(It.IsAny<Document>()), Times.Never);
        }

        [Fact]
        public async Task UpdateDocumentAsync_WithNonExistentDocument_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            var documentId = "nonexistent";
            
            _mockDocumentRepository.Setup(r => r.GetByIdAsync(documentId))
                .ReturnsAsync((Document?)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _documentService.UpdateDocumentAsync(
                    documentId, "Updated", "https://example.com/updated.pdf", 
                    1024, DocumentCategory.Contrat, "application/pdf"));

            Assert.Contains($"Document with ID '{documentId}' not found", exception.Message);
        }

        #endregion
    }
}