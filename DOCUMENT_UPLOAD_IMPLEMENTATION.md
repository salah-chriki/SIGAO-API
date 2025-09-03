# Document Upload Endpoint Implementation

## Overview

A standalone document upload endpoint has been added to the DocumentsController to allow users to upload documents independently of project creation.

## Implementation Details

### 1. New Endpoint
- **Endpoint**: `POST /api/documents/upload`
- **Controller**: `DocumentsController.UploadDocument`
- **Content Type**: `multipart/form-data`
- **Authentication**: Required (Bearer token)

### 2. Request Structure
The endpoint accepts an `UploadDocumentRequest` with:
- `File`: The file to upload (IFormFile)
- `Name`: Display name for the document
- `Category`: Document category (enum value)
- `DaoId`: Reference to the associated DAO
- `Description`: Optional document description

### 3. New DTO: UploadDocumentRequest
```csharp
public class UploadDocumentRequest
{
    [Required]
    public IFormFile File { get; set; }
    
    [Required]
    [StringLength(255, MinimumLength = 1)]
    public string Name { get; set; }
    
    [Required]
    public DocumentCategory Category { get; set; }
    
    [Required]
    public string DaoId { get; set; }
    
    [StringLength(500)]
    public string? Description { get; set; }
}
```

### 4. Key Features

#### File Storage Integration
- Uses existing `FileStorageService` for secure file handling
- Files are stored in `documents/{daoId}` directory structure
- Automatic file validation (size, type, content)
- Unique filename generation to prevent conflicts

#### Document Creation
- Creates document record using existing `DocumentService`
- Generates accessible URLs for file retrieval
- Maps uploaded file metadata to document properties
- Returns created document DTO in response

#### Comprehensive Validation
- Request model validation using data annotations
- File presence and size validation
- Document category validation
- User authentication validation
- Business logic validation through services

#### Error Handling
- Specific error codes for different failure types
- Comprehensive logging for audit trails
- Proper HTTP status codes for different scenarios
- Clean error messages for client consumption

### 5. Controller Dependencies

The DocumentsController has been enhanced with:
- `IFileStorageService` for file operations
- Helper method `GenerateFileUrl` for URL creation
- Enhanced constructor to inject file storage service

### 6. Usage Example

#### cURL Example
```bash
curl -X POST "https://api.example.com/api/documents/upload" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: multipart/form-data" \
  -F "File=@document.pdf" \
  -F "Name=Technical Specification" \
  -F "Category=SpecificationsFonctionnelles" \
  -F "DaoId=dao-12345" \
  -F "Description=Technical specifications for the project"
```

#### Expected Response
```json
{
  "success": true,
  "document": {
    "id": "doc-67890",
    "name": "Technical Specification",
    "url": "/uploads/documents/dao-12345/unique-filename.pdf",
    "size": 2048000,
    "category": "SpecificationsFonctionnelles",
    "type": "application/pdf",
    "daoId": "dao-12345",
    "createdAt": "2023-09-03T10:30:00Z",
    "updatedAt": "2023-09-03T10:30:00Z"
  },
  "message": "Document uploaded successfully"
}
```

### 7. Supported Document Categories
- DossierAppelOffres
- CahierClausesTechniquesParticulieres
- ReglementConsultation
- PlansTechniques
- SpecificationsFonctionnelles
- Contrat
- Autre

### 8. File Storage Configuration
Uses existing configuration from `appsettings.json`:
- Maximum file size: 10MB (configurable)
- Allowed MIME types: PDF, Word, Excel, images, etc.
- Security features: path traversal protection, content validation
- Performance features: compression, range requests, ETag caching

### 9. Security Features
- User authentication required
- File type validation
- File size validation
- Content validation
- Path traversal protection
- Secure file storage with unique names

### 10. Integration with Existing Features
- Works with existing document download endpoint
- Compatible with document search and filtering
- Integrates with bulk operations
- Maintains audit trails through logging
- Uses existing document permission system

## Benefits
- Standalone document upload without project creation
- Consistent with existing architecture and patterns
- Full validation and error handling
- Secure file storage and access
- Comprehensive logging and monitoring
- Easy to extend and maintain