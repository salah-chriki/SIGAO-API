using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.DTOs;
using sigao.api.Exceptions;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Services;
using Xunit;

namespace sigao.api.Tests
{
    /// <summary>
    /// Unit tests for document ownership validation functionality
    /// </summary>
    public class DocumentOwnershipValidationTests
    {
        private readonly Mock<IDocumentRepository> _mockDocumentRepository;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IProjectRepository> _mockProjectRepository;
        private readonly Mock<ILogger<DocumentPermissionService>> _mockLogger;
        private readonly DocumentPermissionService _permissionService;

        public DocumentOwnershipValidationTests()
        {
            _mockDocumentRepository = new Mock<IDocumentRepository>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockProjectRepository = new Mock<IProjectRepository>();
            _mockLogger = new Mock<ILogger<DocumentPermissionService>>();

            _permissionService = new DocumentPermissionService(
                _mockDocumentRepository.Object,
                _mockUserRepository.Object,
                _mockProjectRepository.Object,
                _mockLogger.Object);
        }

        [Fact]
        public async Task ValidateModifyPermissionAsync_WhenUserIsOwner_ShouldNotThrowException()
        {
            // Arrange
            var documentId = "doc123";
            var userId = "user123";
            var document = new Document
            {
                Id = documentId,
                Name = "Test Document",
                UploadedBy = userId,
                DocumentableId = "project123"
            };
            var user = new User { Id = userId, Role = "User" };

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync(document);
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act & Assert
            await _permissionService.ValidateModifyPermissionAsync(documentId, userId);
            // Should not throw any exception
        }

        [Fact]
        public async Task ValidateModifyPermissionAsync_WhenUserIsNotOwner_ShouldThrowDocumentOwnershipException()
        {
            // Arrange
            var documentId = "doc123";
            var userId = "user123";
            var ownerId = "owner456";
            var document = new Document
            {
                Id = documentId,
                Name = "Test Document",
                UploadedBy = ownerId,
                DocumentableId = "project123"
            };
            var user = new User { Id = userId, Role = "User" };

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync(document);
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<DocumentOwnershipException>(
                () => _permissionService.ValidateModifyPermissionAsync(documentId, userId));

            Assert.Equal(DocumentErrorCodes.NotDocumentOwner, exception.ErrorCode);
            Assert.Equal("You can only modify documents that you uploaded", exception.Message);
            Assert.Equal(documentId, exception.DocumentId);
            Assert.Equal(userId, exception.UserId);
            Assert.Equal("modify", exception.Operation);
        }

        [Fact]
        public async Task ValidateModifyPermissionAsync_WhenUserIsAdmin_ShouldNotThrowException()
        {
            // Arrange
            var documentId = "doc123";
            var userId = "admin123";
            var ownerId = "owner456";
            var document = new Document
            {
                Id = documentId,
                Name = "Test Document",
                UploadedBy = ownerId,
                DocumentableId = "project123"
            };
            var user = new User { Id = userId, Role = "Admin" };

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync(document);
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act & Assert
            await _permissionService.ValidateModifyPermissionAsync(documentId, userId);
            // Should not throw any exception
        }

        [Fact]
        public async Task ValidateModifyPermissionAsync_WhenDocumentIsOrphaned_ShouldThrowDocumentOwnershipException()
        {
            // Arrange
            var documentId = "doc123";
            var userId = "user123";
            var document = new Document
            {
                Id = documentId,
                Name = "Test Document",
                UploadedBy = null, // Orphaned document
                DocumentableId = "project123"
            };
            var user = new User { Id = userId, Role = "User" };

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync(document);
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<DocumentOwnershipException>(
                () => _permissionService.ValidateModifyPermissionAsync(documentId, userId));

            Assert.Equal(DocumentErrorCodes.OrphanedDocumentAccess, exception.ErrorCode);
            Assert.Equal("Only administrators can modify documents with no owner", exception.Message);
            Assert.Equal(documentId, exception.DocumentId);
            Assert.Equal(userId, exception.UserId);
            Assert.Equal("modify", exception.Operation);
        }

        [Fact]
        public async Task ValidateDeletePermissionAsync_WhenUserIsOwner_ShouldNotThrowException()
        {
            // Arrange
            var documentId = "doc123";
            var userId = "user123";
            var document = new Document
            {
                Id = documentId,
                Name = "Test Document",
                UploadedBy = userId,
                DocumentableId = "project123"
            };
            var user = new User { Id = userId, Role = "User" };

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync(document);
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act & Assert
            await _permissionService.ValidateDeletePermissionAsync(documentId, userId);
            // Should not throw any exception
        }

        [Fact]
        public async Task ValidateDeletePermissionAsync_WhenUserIsNotOwner_ShouldThrowDocumentOwnershipException()
        {
            // Arrange
            var documentId = "doc123";
            var userId = "user123";
            var ownerId = "owner456";
            var document = new Document
            {
                Id = documentId,
                Name = "Test Document",
                UploadedBy = ownerId,
                DocumentableId = "project123"
            };
            var user = new User { Id = userId, Role = "User" };

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync(document);
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<DocumentOwnershipException>(
                () => _permissionService.ValidateDeletePermissionAsync(documentId, userId));

            Assert.Equal(DocumentErrorCodes.NotDocumentOwner, exception.ErrorCode);
            Assert.Equal("You can only delete documents that you uploaded", exception.Message);
            Assert.Equal(documentId, exception.DocumentId);
            Assert.Equal(userId, exception.UserId);
            Assert.Equal("delete", exception.Operation);
        }

        [Fact]
        public async Task ValidateModifyPermissionAsync_WhenDocumentNotFound_ShouldThrowDocumentOwnershipException()
        {
            // Arrange
            var documentId = "nonexistent";
            var userId = "user123";

            _mockDocumentRepository.Setup(x => x.GetByIdAsync(documentId))
                .ReturnsAsync((Document?)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<DocumentOwnershipException>(
                () => _permissionService.ValidateModifyPermissionAsync(documentId, userId));

            Assert.Equal(DocumentErrorCodes.DocumentNotFound, exception.ErrorCode);
            Assert.Equal("Document not found", exception.Message);
            Assert.Equal(documentId, exception.DocumentId);
            Assert.Equal(userId, exception.UserId);
            Assert.Equal("modify", exception.Operation);
        }
    }
}