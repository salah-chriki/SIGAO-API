using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.DTOs;
using sigao.api.Exceptions;
using sigao.api.Utilities;
using System.Text.Json;
using Xunit;

namespace sigao.api.Tests
{
    /// <summary>
    /// Integration tests for ownership error handling functionality
    /// </summary>
    public class OwnershipErrorHandlingIntegrationTests
    {
        [Fact]
        public void CreateOwnershipErrorResponse_ShouldReturnStandardizedResponse()
        {
            // Arrange
            var exception = new DocumentOwnershipException(
                "You can only modify documents that you uploaded",
                DocumentErrorCodes.NotDocumentOwner,
                "doc123",
                "user456",
                "modify");

            var httpContext = new DefaultHttpContext();
            httpContext.TraceIdentifier = "trace123";
            httpContext.Request.Path = "/api/documents/doc123";
            httpContext.Request.Method = "PATCH";

            // Act
            var response = OwnershipErrorHelper.CreateOwnershipErrorResponse(exception, httpContext);

            // Assert
            Assert.NotNull(response);
            Assert.Equal(DocumentErrorCodes.NotDocumentOwner, response.Error.Code);
            Assert.Equal("You can only modify documents that you uploaded", response.Error.Message);
            Assert.Equal("trace123", response.Error.Details.RequestId);
            Assert.Equal("/api/documents/doc123", response.Error.Details.Path);
            Assert.Equal("PATCH", response.Error.Details.Method);
            Assert.False(response.Error.Details.IsRetryable);
            
            Assert.NotNull(response.Error.Details.AdditionalInfo);
            Assert.Equal("doc123", response.Error.Details.AdditionalInfo["documentId"]);
            Assert.Equal("user456", response.Error.Details.AdditionalInfo["userId"]);
            Assert.Equal("modify", response.Error.Details.AdditionalInfo["operation"]);
        }

        [Theory]
        [InlineData(DocumentErrorCodes.DocumentNotFound, 404)]
        [InlineData(DocumentErrorCodes.ValidationError, 400)]
        [InlineData(DocumentErrorCodes.AuthError, 401)]
        [InlineData(DocumentErrorCodes.NotDocumentOwner, 403)]
        [InlineData(DocumentErrorCodes.OrphanedDocumentAccess, 403)]
        [InlineData(DocumentErrorCodes.OwnershipValidationFailed, 403)]
        public void GetStatusCodeForOwnershipError_ShouldReturnCorrectStatusCode(string errorCode, int expectedStatusCode)
        {
            // Act
            var statusCode = OwnershipErrorHelper.GetStatusCodeForOwnershipError(errorCode);

            // Assert
            Assert.Equal(expectedStatusCode, statusCode);
        }

        [Fact]
        public void LogOwnershipViolation_ShouldLogSecurityWarning()
        {
            // Arrange
            var mockLogger = new Mock<ILogger>();
            var exception = new DocumentOwnershipException(
                "You can only delete documents that you uploaded",
                DocumentErrorCodes.NotDocumentOwner,
                "doc789",
                "user123",
                "delete");

            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.168.1.100");
            httpContext.Request.Headers["User-Agent"] = "Mozilla/5.0 Test Browser";

            // Act
            OwnershipErrorHelper.LogOwnershipViolation(mockLogger.Object, exception, httpContext);

            // Assert
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("SECURITY: Document ownership validation failed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void DocumentOwnershipException_ShouldContainAllRequiredProperties()
        {
            // Arrange
            var message = "Test ownership violation";
            var errorCode = DocumentErrorCodes.NotDocumentOwner;
            var documentId = "doc123";
            var userId = "user456";
            var operation = "modify";
            var innerException = new InvalidOperationException("Inner test exception");

            // Act
            var exception = new DocumentOwnershipException(message, errorCode, documentId, userId, operation, innerException);

            // Assert
            Assert.Equal(message, exception.Message);
            Assert.Equal(errorCode, exception.ErrorCode);
            Assert.Equal(documentId, exception.DocumentId);
            Assert.Equal(userId, exception.UserId);
            Assert.Equal(operation, exception.Operation);
            Assert.Equal(innerException, exception.InnerException);
        }

        [Fact]
        public void DocumentErrorCodes_ShouldContainOwnershipSpecificCodes()
        {
            // Assert - Verify that the new ownership error codes are defined
            Assert.Equal("DOCUMENT_OWNERSHIP_REQUIRED", DocumentErrorCodes.DocumentOwnershipRequired);
            Assert.Equal("NOT_DOCUMENT_OWNER", DocumentErrorCodes.NotDocumentOwner);
            Assert.Equal("ORPHANED_DOCUMENT_ACCESS", DocumentErrorCodes.OrphanedDocumentAccess);
            Assert.Equal("OWNERSHIP_VALIDATION_FAILED", DocumentErrorCodes.OwnershipValidationFailed);
        }
    }
}