# Document File Replacement Feature Implementation

## Overview

A new feature has been added to allow users to replace document files while preserving all existing metadata (name, category, description, etc.). This is useful when users need to update the file content without changing the document's identification or categorization.

## Implementation Details

### 1. New Endpoint
- **Endpoint**: `PUT /api/documents/{documentId}/replace-file`
- **Controller**: `DocumentsController.ReplaceDocumentFile`
- **Content Type**: `multipart/form-data`
- **Authentication**: Required (Bearer token)

### 2. Request Structure
The endpoint accepts a `ReplaceDocumentFileRequest` with:
- `File`: The new file to replace the existing one (IFormFile)

### 3. New DTO: ReplaceDocumentFileRequest
```csharp
public class ReplaceDocumentFileRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;
}
```

### 4. Key Features

#### Metadata Preservation
- **Preserved Properties**: Name, Category, Description, DocumentableId, DocumentableType
- **Updated Properties**: Url, Size, Type (MIME type), UpdatedAt
- All existing metadata remains unchanged

#### File Storage Integration
- Uses existing `FileStorageService` for secure file handling
- Files are stored in the same directory structure as the original: `documents/{daoId}`
- Automatic file validation (size, type, content)
- Unique filename generation to prevent conflicts

#### Old File Cleanup
- Automatically attempts to delete the old file after successful replacement
- Non-blocking cleanup (operation succeeds even if old file deletion fails)
- Comprehensive logging for cleanup operations

#### Comprehensive Validation
- Document existence validation
- User permission validation
- File presence and validity validation
- Business logic validation through existing services

#### Error Handling
- Specific error codes for different failure types
- Comprehensive logging for audit trails
- Proper HTTP status codes for different scenarios
- Clean error messages for client consumption

### 5. Service Layer Enhancement

#### IDocumentManagementService Interface
Added new method:
```csharp
Task<DocumentDto> ReplaceDocumentFileAsync(string documentId, IFormFile newFile, string userId);
```

#### DocumentManagementService Implementation
- Full implementation with comprehensive error handling
- Permission validation using existing permission service
- File storage integration with existing infrastructure
- Automatic URL generation for new files
- Old file cleanup with error resilience

### 6. Security and Permissions
- User authentication required
- Uses existing document permission system
- Validates user can modify the specific document
- Follows existing security patterns and standards

### 7. Usage Example

#### cURL Example
```bash
curl -X PUT "https://api.example.com/api/documents/doc-12345/replace-file" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: multipart/form-data" \
  -F "File=@new-document.pdf"
```

#### Expected Response
```json
{
  "success": true,
  "document": {
    "id": "doc-12345",
    "name": "Technical Specification",
    "url": "/uploads/documents/dao-67890/new-unique-filename.pdf",
    "size": 3072000,
    "category": "SpecificationsFonctionnelles",
    "type": "application/pdf",
    "daoId": "dao-67890",
    "description": "Technical specifications for the project",
    "createdAt": "2023-09-03T10:30:00Z",
    "updatedAt": "2023-09-03T14:45:00Z"
  },
  "message": "Document file replaced successfully"
}
```

### 8. Workflow Overview

1. **Request Validation**: Validates user authentication, request format, and file presence
2. **Document Lookup**: Verifies document exists and retrieves current metadata
3. **Permission Check**: Validates user has modify permissions for the document
4. **File Storage**: Stores new file using existing file storage service
5. **Database Update**: Updates document record with new file information
6. **Old File Cleanup**: Attempts to delete the old file (non-blocking)
7. **Response**: Returns updated document DTO

### 9. Error Scenarios

#### Client Errors (4xx)
- `400 Bad Request`: Invalid token, missing file, validation errors
- `401 Unauthorized`: Invalid or expired authentication token
- `403 Forbidden`: User lacks permission to modify document
- `404 Not Found`: Document does not exist

#### Server Errors (5xx)
- `500 Internal Server Error`: File storage failures, database errors, unexpected exceptions

### 10. Integration with Existing Features
- Compatible with existing document download functionality
- Works with document search and filtering
- Integrates with bulk operations architecture
- Maintains audit trails through comprehensive logging
- Uses existing document permission and validation systems

### 11. Files Modified/Created

#### New Files
- `DTOs/ReplaceDocumentFileRequest.cs` - Request DTO for file replacement

#### Modified Files
- `Interfaces/IDocumentManagementService.cs` - Added ReplaceDocumentFileAsync method
- `Services/DocumentManagementService.cs` - Implemented file replacement logic
- `Controllers/DocumentsController.cs` - Added replace file endpoint

### 12. Benefits
- **Metadata Preservation**: Keeps all document metadata intact
- **User-Friendly**: Simple single-file upload interface
- **Secure**: Full permission validation and authentication
- **Robust**: Comprehensive error handling and logging
- **Efficient**: Automatic cleanup of old files
- **Consistent**: Uses existing patterns and infrastructure
- **Audit-Ready**: Full logging for compliance and debugging

### 13. Use Cases
- **Document Version Updates**: Replace outdated document versions
- **Format Conversion**: Replace document with different format while keeping metadata
- **Content Correction**: Fix document content errors without losing categorization
- **Quality Improvement**: Replace with higher quality scans or better formatted files
- **Compliance Updates**: Replace documents to meet new regulatory requirements

## Technical Considerations
- **File Size Limits**: Uses existing configuration for maximum file size
- **MIME Type Validation**: Validates against allowed file types
- **Concurrent Access**: Thread-safe operations through existing repository patterns
- **Transaction Safety**: Database updates are atomic
- **Storage Efficiency**: Old files are cleaned up to prevent storage bloat