# Database Schema Fix Design Document

## Overview

The current application has a critical database schema synchronization issue where the Entity Framework model configuration conflicts with the actual database schema. The Document entity is configured both as a standalone entity (`DbSet<Document> Documents`) and as an owned entity within the Dao configuration, but the actual database doesn't have a Documents table at all. This causes SQL errors when querying projects and notifications because EF Core generates queries expecting columns that don't exist.

## Architecture

### Current State Analysis

1. **Entity Framework Model**: 
   - Document is defined as a standalone entity inheriting from BaseEntity
   - Document is also configured as an owned entity collection within Dao
   - AppDbContext has `DbSet<Document> Documents` declared

2. **Database Schema**: 
   - No Documents table exists (confirmed by initial migration)
   - EF Core expects Documents to be owned by Dao with `DaoProjectId` foreign key
   - Missing `Type` column that exists in the model

3. **Configuration Conflict**:
   - Dual configuration creates ambiguity in EF Core's query generation
   - Commented-out configuration in OnModelCreating suggests previous attempts to resolve this

### Proposed Solution Architecture

We will implement a **standalone Document entity approach** with proper polymorphic relationships using the existing `DocumentableId` and `DocumentableType` properties. This approach provides:

- Clear separation of concerns
- Flexibility for documents to be associated with any entity type
- Consistent with the existing model design
- Maintains data integrity and referential relationships

## Components and Interfaces

### 1. Document Entity Configuration

**Current Document Model** (no changes needed):
```csharp
public class Document : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public long Size { get; set; }
    public DocumentCategory Category { get; set; }
    public string? Type { get; set; } // mime type
    public string DocumentableId { get; set; } = string.Empty;
    public string DocumentableType { get; set; } = string.Empty;
}
```

**Updated DbContext Configuration**:
- Remove Document configuration from Dao owned entity setup
- Configure Document as standalone entity with proper constraints
- Add indexes for performance on DocumentableId and DocumentableType

### 2. Dao Entity Modification

**Current Dao Model**:
```csharp
public class Dao
{
    // ... existing properties
    public ICollection<Document> Documents { get; set; } = new List<Document>();
}
```

**Updated Approach**:
- Remove Documents navigation property from Dao entity (since it's not owned)
- Create extension methods or repository methods to retrieve documents for a Dao
- Use DocumentableType = "Dao" and DocumentableId = ProjectId for associations

### 3. Repository Pattern Enhancement

**Document Repository**:
- Add methods to query documents by documentable entity
- Implement filtering by DocumentableType and DocumentableId
- Add methods for specific entity types (GetDaoDocuments, GetProjectDocuments, etc.)

## Data Models

### Database Schema Changes

**New Documents Table Structure**:
```sql
CREATE TABLE Documents (
    Id nvarchar(450) NOT NULL PRIMARY KEY,
    Name nvarchar(max) NOT NULL,
    Url nvarchar(max) NOT NULL,
    Size bigint NOT NULL,
    Category int NOT NULL,
    Type nvarchar(max) NULL,
    DocumentableId nvarchar(450) NOT NULL,
    DocumentableType nvarchar(max) NOT NULL,
    CreatedAt datetime2 NOT NULL,
    UpdatedAt datetime2 NOT NULL
);

CREATE INDEX IX_Documents_DocumentableId_DocumentableType 
ON Documents (DocumentableId, DocumentableType);
```

### Entity Relationships

**Polymorphic Association Pattern**:
- Documents can be associated with any entity using DocumentableId + DocumentableType
- For Dao documents: DocumentableType = "Dao", DocumentableId = Project.Id
- For Project documents: DocumentableType = "Project", DocumentableId = Project.Id
- For future entities: DocumentableType = "EntityName", DocumentableId = Entity.Id

### Migration Strategy

**Data Migration Approach**:
1. **Create Documents Table**: New migration to create the Documents table with proper schema
2. **Data Preservation**: Since no Documents table currently exists, no data migration is needed
3. **Configuration Cleanup**: Remove conflicting owned entity configuration
4. **Index Creation**: Add performance indexes for common query patterns

## Error Handling

### Migration Error Scenarios

1. **Migration Failure**: 
   - Implement transaction rollback in migration
   - Provide clear error messages for common issues
   - Include validation steps in migration

2. **Configuration Conflicts**:
   - Remove all conflicting configurations before applying migration
   - Add validation to prevent dual configuration in future

3. **Query Failures**:
   - Update all existing queries that expect owned entity behavior
   - Implement proper error handling for document retrieval

### Runtime Error Prevention

1. **Entity Validation**:
   - Add data annotations for required fields
   - Implement custom validation for DocumentableType values
   - Ensure DocumentableId references valid entities

2. **Query Optimization**:
   - Use proper indexes for DocumentableId/DocumentableType queries
   - Implement efficient loading strategies for document collections

## Testing Strategy

### Unit Tests

1. **Entity Configuration Tests**:
   - Verify Document entity can be saved and retrieved
   - Test polymorphic associations work correctly
   - Validate all Document properties are mapped correctly

2. **Repository Tests**:
   - Test document retrieval by documentable entity
   - Verify filtering and querying functionality
   - Test document creation and updates

### Integration Tests

1. **Migration Tests**:
   - Test migration can be applied successfully
   - Verify rollback functionality works
   - Test migration on empty database

2. **End-to-End Tests**:
   - Test project queries work without SQL errors
   - Test notification queries work without SQL errors
   - Verify document associations work correctly

### Database Tests

1. **Schema Validation**:
   - Verify Documents table is created with correct structure
   - Test indexes are created and functional
   - Validate foreign key constraints work as expected

2. **Performance Tests**:
   - Test query performance with indexes
   - Verify no N+1 query issues
   - Test bulk document operations

## Implementation Phases

### Phase 1: Configuration Cleanup
- Remove conflicting owned entity configuration from AppDbContext
- Update Dao entity to remove Documents navigation property
- Ensure no compilation errors

### Phase 2: Migration Creation
- Create new migration for Documents table
- Include proper indexes and constraints
- Test migration on development database

### Phase 3: Repository Updates
- Update or create DocumentRepository with polymorphic query methods
- Add extension methods for common document operations
- Update existing code that queries documents

### Phase 4: Testing and Validation
- Run comprehensive tests to ensure no regressions
- Validate all project and notification queries work
- Performance testing with realistic data volumes

## Rollback Strategy

### Migration Rollback
- Implement proper Down() method in migration
- Test rollback functionality thoroughly
- Document rollback procedures

### Code Rollback
- Maintain backward compatibility during transition
- Use feature flags if needed for gradual rollout
- Keep previous configuration commented but available

## Performance Considerations

### Query Optimization
- Composite index on (DocumentableId, DocumentableType) for efficient lookups
- Consider additional indexes based on common query patterns
- Use Include() statements judiciously to avoid over-fetching

### Memory Management
- Implement proper disposal patterns for large document collections
- Consider pagination for document lists
- Use streaming for large file operations

This design provides a clean, maintainable solution that resolves the current schema conflicts while maintaining flexibility for future document associations.