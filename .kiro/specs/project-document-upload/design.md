# Design Document

## Overview

The Project Document Upload feature extends the existing project creation functionality to support multipart/form-data requests with file uploads. The design leverages the existing Document model and polymorphic relationship pattern while introducing new services for file handling, validation, and storage. The solution maintains consistency with the current architecture using dependency injection, repository patterns, and comprehensive error handling.

## Architecture

### High-Level Architecture

```mermaid
graph TB
    A[Frontend] -->|multipart/form-data| B[ProjectsController]
    B --> C[IProjectService]
    C --> D[IFileStorageService]
    C --> E[IDocumentService]
    C --> F[IProjectRepository]
    D --> G[File System Storage]
    E --> H[IDocumentRepository]
    F --> I[Database]
    H --> I
```

### Request Flow

1. Frontend sends multipart/form-data with project JSON and files
2. Controller validates request and extracts files
3. ProjectService orchestrates file processing and project creation
4. FileStorageService handles file validation and storage
5. DocumentService creates document records linked to the DAO
6. ProjectRepository persists project with DAO containing document associations
7. Response returns complete project DTO with DAO documents included

## Components and Interfaces

### New Controller Endpoint

```csharp
[HttpPost("with-documents")]
public async Task<IActionResult> CreateWithDocuments([FromForm] CreateProjectWithDocumentsRequest request)
```

### Request Model

```csharp
public class CreateProjectWithDocumentsRequest
{
    [Required]
    public string ProjectData { get; set; } // JSON string of project
    
    public IFormFileCollection? Documents { get; set; }
    
    public string[]? DocumentCategories { get; set; } // Parallel array to Documents
}
```

### New Service Interfaces

#### IFileStorageService
```csharp
public interface IFileStorageService
{
    Task<FileStorageResult> StoreFileAsync(IFormFile file, string directory);
    Task<bool> DeleteFileAsync(string filePath);
    Task<bool> FileExistsAsync(string filePath);
    string GenerateUniqueFileName(string originalFileName);
    bool IsValidFileType(string contentType);
    bool IsValidFileSize(long fileSize);
}
```

#### IDocumentService
```csharp
public interface IDocumentService
{
    Task<Document> CreateDocumentAsync(CreateDocumentRequest request);
    Task<IEnumerable<Document>> CreateDocumentsAsync(IEnumerable<CreateDocumentRequest> requests);
    Task<Document?> GetByIdAsync(string id);
    Task DeleteAsync(string id);
}
```

### Extended IProjectService

```csharp
public interface IProjectService
{
    // Existing methods...
    Task<ProjectDto> CreateWithDocumentsAsync(Project project, IEnumerable<CreateDocumentRequest> documentRequests);
}
```

### Relationship Flow
1. Project contains DAO
2. DAO contains Documents collection
3. Documents are created and associated with the DAO during project creation
4. The polymorphic DocumentableId/DocumentableType pattern links documents to the DAO entity

## Data Models

### FileStorageResult
```csharp
public class FileStorageResult
{
    public bool Success { get; set; }
    public string? FilePath { get; set; }
    public string? FileName { get; set; }
    public string? ErrorMessage { get; set; }
    public long FileSize { get; set; }
}
```

### CreateDocumentRequest
```csharp
public class CreateDocumentRequest
{
    public string Name { get; set; }
    public string Url { get; set; }
    public long Size { get; set; }
    public DocumentCategory Category { get; set; }
    public string? Type { get; set; }
    public string DaoId { get; set; } // Direct reference to DAO
}
```

### Configuration Model
```csharp
public class FileStorageOptions
{
    public string StoragePath { get; set; } = "uploads";
    public long MaxFileSize { get; set; } = 10 * 1024 * 1024; // 10MB
    public string[] AllowedMimeTypes { get; set; } = {
        "application/pdf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "image/jpeg",
        "image/png",
        "text/plain"
    };
}
```

## Error Handling

### Validation Errors
- Invalid file types return 400 Bad Request with specific MIME type error
- File size exceeded returns 400 Bad Request with size limit information
- Missing required project data returns 400 Bad Request with validation details

### Storage Errors
- File storage failures trigger transaction rollback
- Disk space issues return 507 Insufficient Storage
- Permission errors return 500 Internal Server Error with logged details

### Transaction Management
- Project creation and document uploads are wrapped in database transaction
- File storage failures trigger cleanup of any stored files
- Partial failures result in complete rollback of operation

## Testing Strategy

### Unit Tests

#### FileStorageService Tests
- File validation (type, size, name)
- Unique filename generation
- File storage success/failure scenarios
- File deletion and existence checks

#### DocumentService Tests
- Document creation with valid data
- Batch document creation
- Error handling for invalid document data
- Repository interaction verification

#### ProjectService Tests
- Project creation with documents integration
- Transaction rollback scenarios
- Error propagation from dependent services
- DTO mapping with document collections

#### Controller Tests
- Multipart request parsing
- Request validation
- Error response formatting
- Success response structure

### Integration Tests

#### End-to-End Upload Tests
- Complete project creation with multiple documents
- File storage and database persistence verification
- Error scenarios with cleanup verification
- Performance testing with large files

#### Database Integration Tests
- Document-DAO relationship persistence
- Transaction rollback verification
- Concurrent upload handling
- Data integrity constraints

### Performance Tests
- Multiple file upload performance
- Large file handling (up to configured limit)
- Concurrent request handling
- Memory usage during file processing

## Security Considerations

### File Validation
- MIME type validation against whitelist
- File extension verification
- Content scanning for malicious files
- File size limits to prevent DoS attacks

### Storage Security
- Files stored outside web root
- Unique filenames to prevent conflicts
- Access control through application layer
- Regular cleanup of orphaned files

### Input Validation
- Project data JSON validation
- File metadata sanitization
- Path traversal prevention
- Request size limits

## Configuration

### appsettings.json Addition
```json
{
  "FileStorage": {
    "StoragePath": "uploads/documents",
    "MaxFileSize": 10485760,
    "AllowedMimeTypes": [
      "application/pdf",
      "application/msword",
      "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
      "image/jpeg",
      "image/png",
      "text/plain"
    ]
  }
}
```

### Dependency Injection Registration
```csharp
services.Configure<FileStorageOptions>(configuration.GetSection("FileStorage"));
services.AddScoped<IFileStorageService, FileStorageService>();
services.AddScoped<IDocumentService, DocumentService>();
```