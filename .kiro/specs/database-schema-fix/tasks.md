# Implementation Plan

- [x] 1. Clean up Entity Framework configuration conflicts
  - Remove conflicting owned entity configuration for Documents from AppDbContext
  - Remove Documents navigation property from Dao entity model
  - Ensure application compiles without errors after configuration cleanup
  - _Requirements: 2.1, 2.2_

- [x] 2. Create database migration for Documents table
  - Generate new EF Core migration to create standalone Documents table
  - Include proper column definitions (Id, Name, Url, Size, Category, Type, DocumentableId, DocumentableType, CreatedAt, UpdatedAt)
  - Add composite index on DocumentableId and DocumentableType for query performance
  - Implement proper Down() method for migration rollback capability
  - _Requirements: 1.1, 1.2, 4.1, 4.2_

- [x] 3. Update Document entity configuration in DbContext
  - Configure Document as standalone entity with proper constraints
  - Add data annotations and fluent API configuration for required fields
  - Set up proper indexing configuration for DocumentableId and DocumentableType
  - Remove any remaining owned entity references to Documents
  - _Requirements: 2.1, 2.2, 2.3_

- [x] 4. Create Document repository with polymorphic query methods
  - Implement DocumentRepository class with methods to query documents by documentable entity
  - Add GetDocumentsByDocumentableId and GetDocumentsByDocumentableType methods
  - Create specific helper methods like GetDaoDocuments(projectId) and GetProjectDocuments(projectId)
  - Include proper async/await patterns and error handling
  - _Requirements: 1.1, 1.2, 3.1_

- [x] 5. Update existing services to use new Document repository
  - Modify ProjectService to use DocumentService instead of owned entity navigation
  - Update DocumentService to use DocumentRepository for all document operations
  - Implement proper document association logic using DocumentableType = "Dao" pattern
  - Add error handling for document retrieval operations
  - _Requirements: 1.1, 1.2, 3.1_

- [x] 6. Create unit tests for Document entity and repository
  - Write tests for Document entity creation, validation, and persistence
  - Test DocumentRepository methods for querying by documentable entity
  - Create tests for polymorphic associations (Dao documents, Project documents)
  - Test error scenarios and edge cases in document operations
  - _Requirements: 1.1, 1.2, 3.2_

- [x] 7. Create migration rollback functionality tests






  - Write tests to verify migration can be applied successfully on clean database
  - Test migration rollback functionality works correctly
  - Create tests to verify Documents table schema matches entity model
  - Test that indexes are created and functional for query performance
  - _Requirements: 1.1, 1.2, 4.1, 4.2, 4.3_

- [x] 8. Update existing queries to work with standalone Document entity
  - Fix ProjectService to use DocumentService for document queries instead of owned entity joins
  - Update any remaining LINQ queries that expect Documents to be owned entities
  - Test all updated queries return correct results without SQL errors
  - _Requirements: 1.1, 1.2, 3.1_

- [x] 9. Add validation and error handling for Document operations





  - Implement validation for DocumentableType values to ensure they reference valid entity types
  - Add validation to ensure DocumentableId references existing entities
  - Create proper error handling for document creation, update, and deletion operations
  - Add logging for document operations and error scenarios
  - _Requirements: 3.1, 3.2_

- [x] 10. Fix integration tests that reference old Dao.Documents navigation





  - Update ProjectDocumentUploadIntegrationTests to use DocumentService for document verification
  - Remove TODO comments and implement proper document assertions using new repository pattern
  - Test document associations work correctly with polymorphic relationships
  - Verify file upload integration works with new document storage approach
  - _Requirements: 1.1, 1.2, 1.3, 3.2, 3.3_

- [x] 11. Create comprehensive end-to-end tests





  - Write integration tests that verify project queries work without SQL errors
  - Test notification queries work correctly with new Document configuration
  - Create tests for complete document lifecycle (create, read, update, delete)
  - Test document associations work correctly across different entity types
  - _Requirements: 1.1, 1.2, 1.3, 3.2, 3.3_