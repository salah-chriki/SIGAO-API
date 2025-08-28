# Design Document

## Overview

The Document Management API system extends the existing SIGAO architecture to provide comprehensive document operations including CRUD operations, search and filtering, bulk operations, real-time progress tracking, and secure file handling. The design builds upon the existing Document model, repository pattern, and service layer while introducing new specialized services and controllers to handle the complete document lifecycle.

## Architecture

### High-Level Architecture

```mermaid
graph TB
    A[Frontend Client] -->|HTTP/WebSocket| B[DocumentsController]
    A -->|HTTP| C[ProjectsController - Existing]
    B --> D[IDocumentManagementService]
    B --> E[IDocumentSearchService]
    B --> F[IBulkOperationService]
    B --> G[IProgressTrackingService]
    
    D --> H[IDocumentService - Existing]
    D --> I[IFileStorageService - Existing]
    D --> J[IPermissionService]
    
    E --> K[IDocumentRepository - Extended]
    F --> K
    G --> L[WebSocket Hub]
    
    H --> K
    I --> M[File System]
    J --> N[Identity System]
    K --> O[Database]
    
    P[Background Services] --> Q[File Cleanup Service]
    P --> R[Progress Tracking Service]
```

### Request Flow Patterns

#### Document Download Flow
1. Client requests document download with JWT token
2. DocumentsController validates authentication and authorization
3. IPermissionService checks user access rights
4. IDocumentManagementService retrieves document metadata
5. IFileStorageService serves file with appropriate headers
6. Response streams file content to client

#### Document Search Flow
1. Client sends search request with filters and pagination
2. DocumentsController validates query parameters
3. IDocumentSearchService processes search criteria
4. IDocumentRepository executes optimized queries
5. Results are paginated and formatted
6. Response includes documents and pagination metadata

#### Bulk Operations Flow
1. Client submits bulk operation request
2. DocumentsController validates operation and document IDs
3. IBulkOperationService processes operations in batches
4. Each document operation is validated individually
5. Results are collected and reported
6. Response includes success/failure details for each item

## Components and Interfaces

### New Controller: DocumentsController

```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentsController : ControllerBase
{
    [HttpGet("{documentId}/download")]
    public async Task<IActionResult> DownloadDocument(string documentId);
    
    [HttpDelete("{documentId}")]
    public async Task<IActionResult> DeleteDocument(string documentId);
    
    [HttpPatch("{documentId}")]
    public async Task<IActionResult> UpdateDocumentMetadata(string documentId, [FromBody] UpdateDocumentRequest request);
    
    [HttpGet]
    public async Task<IActionResult> SearchDocuments([FromQuery] DocumentSearchRequest request);
    
    [HttpPost("bulk")]
    public async Task<IActionResult> BulkOperations([FromBody] BulkOperationRequest request);
    
    [HttpGet("categories")]
    public async Task<IActionResult> GetDocumentCategories();
}
```

### New Service Interfaces

#### IDocumentManagementService
```csharp
public interface IDocumentManagementService
{
    Task<DocumentDownloadResult> GetDocumentForDownloadAsync(string documentId, string userId);
    Task<DocumentDto> UpdateDocumentMetadataAsync(string documentId, UpdateDocumentRequest request, string userId);
    Task<DocumentDeletionResult> DeleteDocumentAsync(string documentId, string userId);
    Task<bool> CanUserAccessDocumentAsync(string documentId, string userId);
    Task<bool> CanUserModifyDocumentAsync(string documentId, string userId);
}
```

#### IDocumentSearchService
```csharp
public interface IDocumentSearchService
{
    Task<DocumentSearchResult> SearchDocumentsAsync(DocumentSearchRequest request, string userId);
    Task<IEnumerable<DocumentCategoryInfo>> GetDocumentCategoriesAsync();
}
```

#### IBulkOperationService
```csharp
public interface IBulkOperationService
{
    Task<BulkOperationResult> ExecuteBulkDeleteAsync(IEnumerable<string> documentIds, string userId);
    Task<BulkOperationResult> ExecuteBulkUpdateAsync(IEnumerable<string> documentIds, BulkUpdateRequest request, string userId);
}
```

#### IProgressTrackingService
```csharp
public interface IProgressTrackingService
{
    Task<string> StartUploadTrackingAsync(string userId);
    Task UpdateProgressAsync(string uploadId, ProgressUpdate update);
    Task CompleteUploadAsync(string uploadId, UploadCompletionResult result);
    Task ReportErrorAsync(string uploadId, UploadError error);
}
```

#### IPermissionService
```csharp
public interface IPermissionService
{
    Task<bool> CanReadDocumentAsync(string documentId, string userId);
    Task<bool> CanModifyDocumentAsync(string documentId, string userId);
    Task<bool> CanDeleteDocumentAsync(string documentId, string userId);
    Task<IEnumerable<string>> GetAccessibleDocumentIdsAsync(string userId);
}
```

### Extended Repository Interface

```csharp
public interface IDocumentRepository : IRepository<Document>
{
    // Existing methods...
    
    // New search and filtering methods
    Task<(IEnumerable<Document> Documents, int TotalCount)> SearchDocumentsAsync(
        string? searchTerm,
        DocumentCategory? category,
        string? projectId,
        string? userId,
        int offset,
        int limit,
        string sortBy,
        string sortOrder);
    
    Task<IEnumerable<Document>> GetDocumentsByIdsAsync(IEnumerable<string> documentIds);
    Task<IEnumerable<Document>> GetDocumentsReferencedByActiveProjectsAsync(IEnumerable<string> documentIds);
    Task<bool> IsDocumentReferencedByActiveProjectAsync(string documentId);
    Task<int> GetDocumentCountByUserAsync(string userId);
    Task<long> GetTotalDocumentSizeByUserAsync(string userId);
}
```

## Data Models

### Request Models

#### DocumentSearchRequest
```csharp
public class DocumentSearchRequest
{
    public string? Search { get; set; }
    public DocumentCategory? Category { get; set; }
    public string? ProjectId { get; set; }
    public string? UserId { get; set; }
    public int Limit { get; set; } = 50;
    public int Offset { get; set; } = 0;
    public string SortBy { get; set; } = "uploadDate";
    public string SortOrder { get; set; } = "desc";
}
```

#### UpdateDocumentRequest
```csharp
public class UpdateDocumentRequest
{
    public string? Name { get; set; }
    public DocumentCategory? Category { get; set; }
    public string? Description { get; set; }
}
```

#### BulkOperationRequest
```csharp
public class BulkOperationRequest
{
    [Required]
    public string Operation { get; set; } // "delete" or "update"
    
    [Required]
    public IEnumerable<string> DocumentIds { get; set; }
    
    public BulkUpdateRequest? Updates { get; set; }
    public bool Force { get; set; } = false;
}
```

#### BulkUpdateRequest
```csharp
public class BulkUpdateRequest
{
    public DocumentCategory? Category { get; set; }
    public string? Description { get; set; }
}
```

### Response Models

#### DocumentSearchResult
```csharp
public class DocumentSearchResult
{
    public IEnumerable<DocumentDto> Documents { get; set; }
    public PaginationInfo Pagination { get; set; }
    public DocumentSearchFilters Filters { get; set; }
}
```

#### DocumentDownloadResult
```csharp
public class DocumentDownloadResult
{
    public bool Success { get; set; }
    public Stream? FileStream { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public long FileSize { get; set; }
    public string? ErrorMessage { get; set; }
}
```

#### BulkOperationResult
```csharp
public class BulkOperationResult
{
    public bool Success { get; set; }
    public string Operation { get; set; }
    public BulkOperationStats Results { get; set; }
    public IEnumerable<BulkOperationDetail> Details { get; set; }
}

public class BulkOperationStats
{
    public int Processed { get; set; }
    public int Successful { get; set; }
    public int Failed { get; set; }
}

public class BulkOperationDetail
{
    public string DocumentId { get; set; }
    public string Status { get; set; } // "success" or "error"
    public string Message { get; set; }
    public ErrorDetail? Error { get; set; }
}
```

#### DocumentCategoryInfo
```csharp
public class DocumentCategoryInfo
{
    public string Value { get; set; }
    public string Label { get; set; }
    public string Description { get; set; }
}
```

### Progress Tracking Models

#### ProgressUpdate
```csharp
public class ProgressUpdate
{
    public long Loaded { get; set; }
    public long Total { get; set; }
    public int Percentage { get; set; }
    public string? CurrentFile { get; set; }
    public int CompletedFiles { get; set; }
    public int TotalFiles { get; set; }
}
```

#### UploadCompletionResult
```csharp
public class UploadCompletionResult
{
    public string ProjectId { get; set; }
    public int DocumentsCreated { get; set; }
    public long TotalSize { get; set; }
}
```

## Error Handling

### Standardized Error Response Format

```csharp
public class ApiErrorResponse
{
    public ApiError Error { get; set; }
}

public class ApiError
{
    public string Code { get; set; }
    public string Message { get; set; }
    public ApiErrorDetails Details { get; set; }
}

public class ApiErrorDetails
{
    public DateTime Timestamp { get; set; }
    public string? RequestId { get; set; }
    public string? Path { get; set; }
    public string? Method { get; set; }
    public Dictionary<string, object>? AdditionalInfo { get; set; }
}
```

### Error Code Mapping

```csharp
public static class DocumentErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string AuthError = "AUTH_ERROR";
    public const string PermissionError = "PERMISSION_ERROR";
    public const string DocumentNotFound = "DOCUMENT_NOT_FOUND";
    public const string DocumentInUse = "DOCUMENT_IN_USE";
    public const string FileSizeError = "FILE_SIZE_ERROR";
    public const string FileTypeError = "FILE_TYPE_ERROR";
    public const string NetworkError = "NETWORK_ERROR";
    public const string ServerError = "SERVER_ERROR";
    public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
    public const string TimeoutError = "TIMEOUT_ERROR";
}
```

### Exception Handling Middleware

```csharp
public class DocumentApiExceptionMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next);
    private ApiErrorResponse CreateErrorResponse(Exception exception, HttpContext context);
    private (int statusCode, string errorCode) MapExceptionToError(Exception exception);
}
```

## Security Implementation

### Permission-Based Access Control

```csharp
public class DocumentPermissionService : IPermissionService
{
    // Role-based permissions
    private readonly Dictionary<string, DocumentPermissions> _rolePermissions;
    
    // Document ownership validation
    public async Task<bool> IsDocumentOwnerAsync(string documentId, string userId);
    
    // Project-based access validation
    public async Task<bool> HasProjectAccessAsync(string projectId, string userId);
    
    // Admin override capabilities
    public async Task<bool> IsAdminUserAsync(string userId);
}
```

### File Security Measures

```csharp
public class SecureFileStorageService : IFileStorageService
{
    // Path traversal prevention
    private string SanitizeFileName(string fileName);
    
    // MIME type validation
    private bool ValidateMimeType(string contentType, byte[] fileContent);
    
    // Virus scanning integration
    private async Task<bool> ScanFileForMalwareAsync(Stream fileStream);
    
    // Secure file serving
    private async Task<Stream> GetSecureFileStreamAsync(string filePath);
}
```

## Performance Optimizations

### Database Query Optimization

```csharp
public class OptimizedDocumentRepository : IDocumentRepository
{
    // Indexed search queries
    public async Task<(IEnumerable<Document>, int)> SearchDocumentsAsync(DocumentSearchRequest request)
    {
        // Use database indexes on Name, Category, DocumentableId, CreatedAt
        // Implement full-text search for document names
        // Use pagination with OFFSET/LIMIT
        // Include total count in single query
    }
    
    // Batch operations
    public async Task<IEnumerable<Document>> GetDocumentsByIdsAsync(IEnumerable<string> documentIds)
    {
        // Use IN clause for efficient batch retrieval
        // Include related data with Include() statements
    }
}
```

### File Streaming and Caching

```csharp
public class StreamingFileService
{
    // Range request support for large files
    public async Task<Stream> GetFileStreamAsync(string filePath, long? rangeStart, long? rangeEnd);
    
    // Memory-efficient file operations
    public async Task<Stream> GetBufferedFileStreamAsync(string filePath, int bufferSize = 8192);
    
    // ETag generation for caching
    public string GenerateETag(string filePath, DateTime lastModified);
}
```

### Background Processing

```csharp
public class DocumentBackgroundService : BackgroundService
{
    // Orphaned file cleanup
    public async Task CleanupOrphanedFilesAsync();
    
    // Progress tracking cleanup
    public async Task CleanupExpiredProgressTrackingAsync();
    
    // File system optimization
    public async Task OptimizeFileStorageAsync();
}
```

## WebSocket Integration

### Progress Tracking Hub

```csharp
public class DocumentProgressHub : Hub
{
    public async Task JoinUploadGroup(string uploadId);
    public async Task LeaveUploadGroup(string uploadId);
}

public class ProgressTrackingService : IProgressTrackingService
{
    private readonly IHubContext<DocumentProgressHub> _hubContext;
    
    public async Task UpdateProgressAsync(string uploadId, ProgressUpdate update)
    {
        await _hubContext.Clients.Group($"upload-{uploadId}")
            .SendAsync("ProgressUpdate", new
            {
                type = "progress",
                uploadId,
                progress = update
            });
    }
}
```

## Configuration and Deployment

### Enhanced Configuration

```json
{
  "DocumentManagement": {
    "FileStorage": {
      "StoragePath": "uploads/documents",
      "MaxFileSize": 10485760,
      "MaxTotalUploadSize": 52428800,
      "AllowedMimeTypes": [
        "application/pdf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "image/jpeg",
        "image/png",
        "text/plain"
      ],
      "EnableVirusScanning": true,
      "CleanupOrphanedFilesIntervalHours": 24
    },
    "Search": {
      "DefaultPageSize": 50,
      "MaxPageSize": 100,
      "EnableFullTextSearch": true
    },
    "BulkOperations": {
      "MaxBatchSize": 100,
      "TimeoutMinutes": 30
    },
    "ProgressTracking": {
      "TrackingExpirationHours": 2,
      "UpdateIntervalMs": 1000
    }
  }
}
```

### Dependency Injection Registration

```csharp
public static class DocumentManagementServiceExtensions
{
    public static IServiceCollection AddDocumentManagement(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Configuration
        services.Configure<DocumentManagementOptions>(
            configuration.GetSection("DocumentManagement"));
        
        // Core services
        services.AddScoped<IDocumentManagementService, DocumentManagementService>();
        services.AddScoped<IDocumentSearchService, DocumentSearchService>();
        services.AddScoped<IBulkOperationService, BulkOperationService>();
        services.AddScoped<IProgressTrackingService, ProgressTrackingService>();
        services.AddScoped<IPermissionService, DocumentPermissionService>();
        
        // Background services
        services.AddHostedService<DocumentBackgroundService>();
        
        // SignalR for progress tracking
        services.AddSignalR();
        
        return services;
    }
}
```

## Testing Strategy

### Unit Testing Approach

#### Service Layer Tests
```csharp
public class DocumentManagementServiceTests
{
    // Permission validation tests
    [Test] public async Task GetDocumentForDownload_UserHasPermission_ReturnsDocument();
    [Test] public async Task GetDocumentForDownload_UserLacksPermission_ThrowsUnauthorized();
    
    // File operation tests
    [Test] public async Task DeleteDocument_DocumentExists_DeletesFileAndRecord();
    [Test] public async Task DeleteDocument_DocumentInUse_ThrowsConflict();
    
    // Metadata update tests
    [Test] public async Task UpdateMetadata_ValidData_UpdatesDocument();
    [Test] public async Task UpdateMetadata_InvalidCategory_ThrowsValidation();
}
```

#### Repository Tests
```csharp
public class DocumentRepositoryTests
{
    // Search functionality tests
    [Test] public async Task SearchDocuments_WithFilters_ReturnsFilteredResults();
    [Test] public async Task SearchDocuments_WithPagination_ReturnsCorrectPage();
    
    // Bulk operation tests
    [Test] public async Task GetDocumentsByIds_ValidIds_ReturnsDocuments();
    [Test] public async Task IsDocumentReferenced_ActiveProject_ReturnsTrue();
}
```

### Integration Testing

#### End-to-End API Tests
```csharp
public class DocumentApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    [Test] public async Task DownloadDocument_ValidRequest_ReturnsFile();
    [Test] public async Task SearchDocuments_WithFilters_ReturnsResults();
    [Test] public async Task BulkDelete_MixedPermissions_ReturnsPartialSuccess();
    [Test] public async Task ProgressTracking_WebSocket_ReceivesUpdates();
}
```

### Performance Testing

#### Load Testing Scenarios
- Concurrent document downloads
- Large file upload handling
- Bulk operations with many documents
- Search performance with large datasets
- WebSocket connection scaling

This comprehensive design provides a robust foundation for implementing the complete document management API system while maintaining consistency with the existing SIGAO architecture and ensuring scalability, security, and performance.