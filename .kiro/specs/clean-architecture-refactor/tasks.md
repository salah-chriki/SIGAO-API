# Implementation Plan

- [x] 1. Set up Clean Architecture project structure






  - Create four separate projects: SIGAO.Core, SIGAO.Application, SIGAO.Infrastructure, SIGAO.WebAPI
  - Configure project references following dependency inversion (Core has no deps, Application → Core, Infrastructure → Core+Application, WebAPI → Application+Infrastructure)
  - Set up solution file with proper project organization
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5_
-


- [-] 2. Create Core layer foundation




  - [ ] 2.1 Move domain entities to Core/Entities
    - Move Project, ProjectMaster, User, Bid, ProjectHistory, Notification entities from Models/ to Core/Entities/
    - Remove infrastructure dependencies (EF attributes, navigation properties) from entities
    - Add domain validation methods to entities


    - _Requirements: 2.1, 2.2, 2.3_

  - [ ] 2.2 Create repository interfaces in Core/Interfaces
    - Define IRepository<T> base interface


    - Create specific repository interfaces (IProjectRepository, IUserRepository, etc.)
    - Define domain service interfaces (IBidDomainService, IProjectDomainService)
    - _Requirements: 2.4_

  - [ ] 2.3 Create domain exceptions in Core/Exceptions
    - Implement base DomainException class
    - Create specific exceptions (ProjectNotFoundException, InvalidBidException, etc.)
    - _Requirements: 2.5_

- [ ] 3. Create Application layer with CQRS
  - [ ] 3.1 Set up MediatR and CQRS structure
    - Install MediatR package in Application project
    - Create Commands/ and Queries/ folder structure
    - Set up base command and query classes
    - _Requirements: 3.2_

  - [ ] 3.2 Move and refactor DTOs to Application layer
    - Move existing DTOs from DTOs/ folder to Application/DTOs/
    - Create AutoMapper profiles for entity-DTO mapping
    - Remove direct entity references from DTOs
    - _Requirements: 3.1, 3.3_

  - [ ] 3.3 Implement Project CQRS handlers
    - Create CreateProjectCommand and handler
    - Create GetProjectByIdQuery and handler
    - Create UpdateProjectCommand and handler
    - Create DeleteProjectCommand and handler
    - Create GetProjectsByProjectMasterQuery and handler
    - _Requirements: 3.2, 3.4_

  - [ ] 3.4 Add FluentValidation for commands
    - Install FluentValidation package
    - Create validators for all command classes
    - Set up validation pipeline behavior
    - _Requirements: 3.5_

- [ ] 4. Create Infrastructure layer
  - [ ] 4.1 Move Entity Framework components to Infrastructure
    - Move AppDbContext from Data/ to Infrastructure/Persistence/Contexts/
    - Move existing repositories to Infrastructure/Persistence/Repositories/
    - Create entity configurations in Infrastructure/Persistence/Configurations/
    - _Requirements: 4.1, 4.3_

  - [ ] 4.2 Implement repository pattern properly
    - Update repository implementations to implement Core interfaces
    - Remove business logic from repositories
    - Add proper async/await patterns and error handling
    - _Requirements: 4.2_

  - [ ] 4.3 Set up Infrastructure dependency injection
    - Create DependencyInjection extension class for Infrastructure services
    - Register DbContext, repositories, and external services
    - Configure Entity Framework with proper connection strings
    - _Requirements: 4.5, 7.1, 7.2_

- [ ] 5. Refactor WebAPI layer
  - [ ] 5.1 Update controllers to use MediatR
    - Refactor ProjectsController to use MediatR commands/queries
    - Remove direct service dependencies from controllers
    - Simplify controller methods to handle only HTTP concerns
    - _Requirements: 5.1, 5.2_

  - [ ] 5.2 Implement global exception handling middleware
    - Create GlobalExceptionHandlingMiddleware
    - Handle domain exceptions, validation exceptions, and general exceptions
    - Return consistent error response format
    - _Requirements: 5.3, 6.1, 6.3, 6.4_

  - [ ] 5.3 Add input validation and response formatting
    - Implement model validation attributes
    - Create consistent API response wrappers
    - Add proper HTTP status code handling
    - _Requirements: 5.5, 5.6_

- [ ] 6. Update remaining controllers and services
  - [ ] 6.1 Refactor UserController and related components
    - Create User CQRS commands and queries
    - Update UserController to use MediatR
    - Move UserService logic to command/query handlers
    - _Requirements: 8.2_

  - [ ] 6.2 Refactor ProjectMasterController and related components
    - Create ProjectMaster CQRS commands and queries
    - Update ProjectMasterController to use MediatR
    - Move ProjectMasterService logic to command/query handlers
    - _Requirements: 8.2_

  - [ ] 6.3 Refactor remaining controllers (Directions, Divisions, Notifications)
    - Create CQRS handlers for Direction, Division, and Notification entities
    - Update controllers to use MediatR pattern
    - Preserve existing API contracts and functionality
    - _Requirements: 8.2_

- [ ] 7. Configure dependency injection across all layers
  - [ ] 7.1 Set up Core layer dependency injection
    - Create DependencyInjection extension for Core services
    - Register domain services with appropriate lifetimes
    - _Requirements: 7.1, 7.3_

  - [ ] 7.2 Set up Application layer dependency injection
    - Create DependencyInjection extension for Application services
    - Register MediatR, AutoMapper, FluentValidation, and pipeline behaviors
    - Configure service lifetimes appropriately (Transient for handlers)
    - _Requirements: 7.1, 7.3_

  - [ ] 7.3 Update Program.cs with layered service registration
    - Update Program.cs to call all layer DI extensions in correct order
    - Preserve existing configurations (logging, CORS, Swagger, database)
    - Ensure proper service lifetime management
    - _Requirements: 7.2, 7.4_

- [ ] 8. Preserve existing functionality and configurations
  - [ ] 8.1 Maintain database compatibility
    - Ensure Entity Framework configurations preserve existing schema
    - Test that all existing migrations still work
    - Verify owned entities (Dao, Bids, Contract) are properly configured
    - _Requirements: 8.3_

  - [ ] 8.2 Preserve API contracts
    - Ensure all existing endpoints return identical responses
    - Maintain existing DTO structures and property names
    - Test CRUD operations for all entities
    - _Requirements: 8.1, 8.4_

  - [ ] 8.3 Maintain existing configurations
    - Preserve Serilog logging configuration
    - Maintain CORS policy settings
    - Keep Swagger/OpenAPI documentation working
    - Ensure connection string and environment configurations work
    - _Requirements: 8.5_

- [ ] 9. Add comprehensive error handling and validation
  - [ ] 9.1 Implement validation pipeline
    - Set up FluentValidation pipeline behavior in MediatR
    - Create validation rules for all command objects
    - Handle validation errors consistently across all endpoints
    - _Requirements: 6.2_

  - [ ] 9.2 Add structured logging throughout layers
    - Add logging to all command/query handlers
    - Implement correlation IDs for request tracking
    - Maintain existing log levels and structured logging format
    - _Requirements: 6.5_

- [ ] 10. Final integration and testing
  - [ ] 10.1 Integration testing setup
    - Create integration tests for all refactored endpoints
    - Test complete request flow through all layers
    - Verify database operations work correctly
    - _Requirements: 8.1, 8.2_

  - [ ] 10.2 Verify backward compatibility
    - Test all existing API endpoints return expected responses
    - Verify database schema remains unchanged
    - Confirm all business logic produces same results
    - Test error scenarios return appropriate responses
    - _Requirements: 8.1, 8.2, 8.3, 8.4, 8.5_