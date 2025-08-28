# Implementation Plan

- [x] 1. Create core data models and configuration
  - Create FileStorageOptions configuration class with validation attributes
  - Create FileStorageResult model for file operation responses
  - Create CreateDocumentRequest model with DaoId reference for DAO association
  - Create CreateProjectWithDocumentsRequest model for multipart requests
  - _Requirements: 2.2, 2.4, 4.2_

- [x] 2. Implement file storage service interface and implementation
  - Create IFileStorageService interface with file validation and storage methods
  - Implement FileStorageService with file type validation, size checking, and unique filename generation
  - Add file storage methods for saving, deleting, and checking file existence
  - Write unit tests for file validation logic and storage operations
  - _Requirements: 2.1, 2.2, 2.3, 2.5_

- [x] 3. Create document service for database operations
  - Create IDocumentService interface for document CRUD operations
  - Implement DocumentService with methods to create documents associated with DAO
  - Add document retrieval and deletion methods with DAO relationship handling
  - Write unit tests for document-DAO association and error handling
  - _Requirements: 1.2, 3.3, 4.2_

- [x] 4. Extend project service for document integration
  - Add CreateWithDocumentsAsync method to IProjectService interface
  - Implement logic to create project, then associate documents with the project's DAO
  - Add transaction management for project creation and DAO document association
  - Write unit tests for integrated project-DAO-document creation workflow
  - _Requirements: 1.1, 1.4, 4.1, 4.2_

- [x] 5. Create new controller endpoint for multipart uploads
  - Add CreateWithDocuments endpoint to ProjectsController
  - Implement multipart request parsing and validation
  - Add proper error handling and response formatting
  - Write unit tests for controller endpoint with various request scenarios
  - _Requirements: 1.1, 1.3, 4.1, 4.3_

- [x] 6. Configure dependency injection and file storage settings
  - Add FileStorageOptions configuration to appsettings.json
  - Register new services in dependency injection container
  - Configure file storage path and validation settings
  - Write integration tests to verify service registration and configuration
  - _Requirements: 2.1, 2.2, 4.2_

- [x] 7. Integrate file storage with document creation workflow
  - Modify CreateWithDocumentsAsync to use FileStorageService for actual file storage
  - Update document creation to store files and generate proper URLs
  - Add file cleanup logic for transaction rollback scenarios
  - Implement proper file path generation and URL mapping
  - _Requirements: 1.4, 2.1, 2.3, 2.5_

- [x] 8. Complete file URL generation and static file serving






  - Complete the GenerateFileUrl method in ProjectService to return proper accessible URLs
  - Verify static file serving configuration works correctly with uploaded files
  - Test file access through the /files endpoint
  - _Requirements: 5.3, 5.4_

- [x] 9. Create comprehensive end-to-end integration tests





  - Write ProjectDocumentUploadIntegrationTests class for complete workflow testing
  - Test actual file storage, database persistence, and DAO-document relationship
  - Verify document metadata and file URLs are correctly returned in project DTO

  - Test error scenarios with file storage failures and transaction rollback
  - Test concurrent upload scenarios and file system operations
  - _Requirements: 1.3, 5.1, 5.2, 5.3, 5.4_

- [ ] 10. Add controller unit tests for document upload endpoint
  - Write unit tests for CreateWithDocuments endpoint in ProjectsController
  - Test multipart request parsing and validation scenarios
  - Test error handling for invalid files, categories, and project data
  - Test successful creation with various file types and categories
  - _Requirements: 1.1, 1.3, 4.1, 4.3_