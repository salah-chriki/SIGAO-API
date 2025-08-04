# Design Document

## Overview

This design outlines the refactoring of the SIGAO API from its current layered architecture to Clean Architecture. The refactor will reorganize the existing codebase into four distinct projects following dependency inversion principles, while preserving all existing functionality. The design emphasizes separation of concerns, testability, and maintainability through proper layer isolation and dependency management.

## Architecture

### Current State Analysis
The existing application has the following issues:
- Mixed concerns with all components at the same level
- Direct dependencies between controllers and repositories
- Business logic scattered across services and controllers
- No clear separation between domain and application logic
- Infrastructure concerns mixed with business logic

### Target Architecture
The Clean Architecture implementation will consist of four projects:

```
SIGAO.Core (Domain Layer)
├── Entities/
├── ValueObjects/
├── Enums/
├── Interfaces/
└── Exceptions/

SIGAO.Application (Application Layer)
├── DTOs/
├── Interfaces/
├── Mappings/
├── Validators/
└── Behaviors/

SIGAO.Infrastructure (Infrastructure Layer)
├── Persistence/
│   ├── Contexts/
│   ├── Configurations/
│   ├── Repositories/
│   └── Migrations/
├── Services/
└── DependencyInjection/

SIGAO.WebAPI (Presentation Layer)
├── Controllers/
├── Middleware/
├── Filters/
├── Extensions/
└── Program.cs
```

### Dependency Flow
- **Core**: No dependencies (pure domain)
- **Application**: Depends only on Core
- **Infrastructure**: Depends on Core and Application
- **WebAPI**: Depends on Application and Infrastructure (not Core directly)

## Components and Interfaces

### Core Layer Components

#### Domain Entities
Current models will be moved to Core/Entities with business logic encapsulation:
- `Project` - Core project entity with business rules
- `ProjectMaster` - Project master entity
- `User` - User entity with domain validation
- `Bid` - Bid entity with business logic
- `ProjectHistory` - History tracking entity
- `Notification` - Notification entity

#### Repository Interfaces
Repository contracts will be defined in Core/Interfaces:
```csharp
public interface IProjectRepository : IRepository<Project>
{
    Task<Project?> GetWithDetailsAsync(string id);
    Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId);
    Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId);
    Task<IEnumerable<Project>> GetByStageAsync(string stage);
}
```

#### Domain Services
Business logic will be encapsulated in domain services:
```csharp
public interface IBidDomainService
{
    void ValidateBid(Bid bid);
    void AwardBid(Project project, int bidId);
    bool CanModifyBid(Bid bid, string userId);
}
```

### Application Layer Components

#### Application Services
Application services will orchestrate domain operations and handle use cases:
```csharp
public interface IProjectService
{
    Task<ProjectDto?> GetByIdAsync(string id);
    Task<IEnumerable<ProjectDto>> GetAllAsync();
    Task<ProjectDto> CreateAsync(CreateProjectRequest request);
    Task UpdateAsync(string id, UpdateProjectRequest request);
    Task DeleteAsync(string id);
}

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _repository;
    private readonly IBidDomainService _bidService;
    
    public ProjectService(IProjectRepository repository, IBidDomainService bidService)
    {
        _repository = repository;
        _bidService = bidService;
    }
    
    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request)
    {
        var project = new Project(request.Name, request.ProjectMasterId, request.InitiatorId);
        var created = await _repository.AddAsync(project);
        return ProjectMapper.ToDto(created);
    }
}
```

#### DTOs and Mapping
Current DTOs will be moved to Application/DTOs with mapping logic:
```csharp
public class ProjectMappingProfile : Profile
{
    public ProjectMappingProfile()
    {
        CreateMap<Project, ProjectDto>().ReverseMap();
        CreateMap<CreateProjectRequest, Project>();
    }
}
```

#### Validation
FluentValidation will be implemented for request validation:
```csharp
public class CreateProjectRequestValidator : AbstractValidator<CreateProjectRequest>
{
    public CreateProjectRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ProjectMasterId).NotEmpty();
        RuleFor(x => x.InitiatorId).NotEmpty();
    }
}
```

### Infrastructure Layer Components

#### Entity Framework Configuration
Current DbContext will be moved to Infrastructure with proper entity configurations:
```csharp
public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        // Additional configurations
    }
}
```

#### Repository Implementations
Current repositories will be moved to Infrastructure/Persistence/Repositories:
```csharp
public class ProjectRepository : Repository<Project>, IProjectRepository
{
    public ProjectRepository(AppDbContext context) : base(context) { }
    
    public async Task<Project?> GetWithDetailsAsync(string id)
    {
        return await _context.Projects
            .Include(p => p.ProjectMaster)
            .Include(p => p.Initiator)
            .Include(p => p.Bids)
            .Include(p => p.History)
            .FirstOrDefaultAsync(p => p.Id == id);
    }
}
```

### WebAPI Layer Components

#### Controllers
Controllers will be simplified to handle only HTTP concerns and delegate to application services:
```csharp
[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProjectDto>> Get(string id)
    {
        var result = await _projectService.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectRequest request)
    {
        var result = await _projectService.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }
}
```

#### Global Exception Handling
A middleware will handle all exceptions consistently:
```csharp
public class GlobalExceptionHandlingMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }
}
```

## Data Models

### Entity Relationships
The existing entity relationships will be preserved:
- Project → ProjectMaster (Many-to-One)
- Project → User (Many-to-One, Initiator)
- Project → Bid (One-to-Many, Owned Entity)
- Project → ProjectHistory (One-to-Many)
- Project → Dao (One-to-One, Owned Entity)
- Project → Contract (One-to-One, Owned Entity)

### Database Schema
The current database schema will remain unchanged to ensure compatibility. Entity Framework configurations will be moved to Infrastructure layer with proper separation.

## Error Handling

### Exception Hierarchy
Custom exceptions will be defined in the Core layer:
```csharp
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}

public class ProjectNotFoundException : DomainException
{
    public ProjectNotFoundException(string projectId) 
        : base($"Project with ID {projectId} was not found") { }
}

public class InvalidBidException : DomainException
{
    public InvalidBidException(string message) : base(message) { }
}
```

### Error Response Format
Consistent error responses will be returned:
```csharp
public class ErrorResponse
{
    public string Type { get; set; }
    public string Title { get; set; }
    public int Status { get; set; }
    public string Detail { get; set; }
    public Dictionary<string, string[]> Errors { get; set; }
}
```

### Validation Error Handling
FluentValidation errors will be handled by a pipeline behavior:
```csharp
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var failures = _validators
            .Select(v => v.Validate(request))
            .SelectMany(result => result.Errors)
            .Where(error => error != null)
            .ToList();

        if (failures.Any())
            throw new ValidationException(failures);

        return await next();
    }
}
```


### Dependency Injection Configuration
Each layer will have its own DI extension method:

**Core Layer:**
```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddScoped<IBidDomainService, BidDomainService>();
        return services;
    }
}
```

**Application Layer:**
```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }
}
```

**Infrastructure Layer:**
```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));
        
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        // Additional repository registrations
        
        return services;
    }
}
```

This design ensures proper separation of concerns while maintaining all existing functionality and providing a solid foundation for future development.