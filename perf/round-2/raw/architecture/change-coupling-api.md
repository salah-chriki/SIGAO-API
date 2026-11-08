# Change coupling — `SIGAO-API`

205 commits analysed (non-merge, since 2000-01-01); 11 bulk commits (> 30 files) skipped.
Pairs shown: shared commits ≥ 4 and degree ≥ 50%.

## Hotspots (most-revised files)

| revisions | file |
|---:|---|
| 54 | `Services/ProjectService.cs` |
| 36 | `Controllers/ProjectsController.cs` |
| 31 | `Repositories/ProjectRepository.cs` |
| 22 | `Interfaces/IProjectService.cs` |
| 22 | `Mappers/ProjectMapper.cs` |
| 19 | `Program.cs` |
| 18 | `Data/AppDbContext.cs` |
| 15 | `Services/UserService.cs` |
| 14 | `Repositories/UserRepository.cs` |
| 12 | `appsettings.json` |
| 12 | `Controllers/ProjectMastersController.cs` |
| 12 | `Controllers/UsersController.cs` |
| 11 | `Services/ProjectPropertiesService.cs` |
| 11 | `Services/NotificationService.cs` |
| 10 | `Extensions/ServiceCollectionExtensions.cs` |
| 10 | `.gitignore` |
| 10 | `Mappers/ProjectHistoryMapper.cs` |
| 9 | `Interfaces/IProjectRepository.cs` |
| 9 | `Models/User.cs` |
| 9 | `Models/ProjectHistory.cs` |
| 9 | `DTOs/ProjectDto.cs` |
| 8 | `Controllers/AuthController.cs` |
| 8 | `Controllers/NotificationsController.cs` |
| 8 | `Interfaces/IUserService.cs` |
| 8 | `Models/Project.cs` |

## Coupled pairs

| degree | shared | file A | file B |
|---:|---:|---|---|
| 100% | 5 | `docs/Datetime-fields/api-datetime-fields.md` | `docs/Datetime-fields/backend-datetime-fields.md` |
| 100% | 5 | `docs/Datetime-fields/api-datetime-fields.md` | `docs/Datetime-fields/db-datetime-fields.md` |
| 100% | 5 | `docs/Datetime-fields/backend-datetime-fields.md` | `docs/Datetime-fields/db-datetime-fields.md` |
| 100% | 4 | `Interfaces/IDocumentService.cs` | `Services/DocumentService.cs` |
| 91% | 5 | `Interfaces/IProjectMasterService.cs` | `Services/ProjectMasterService.cs` |
| 89% | 4 | `Interfaces/IDocumentRepository.cs` | `Repositories/DocumentRepository.cs` |
| 73% | 4 | `Controllers/DocumentsController.cs` | `Services/DocumentManagementService.cs` |
| 70% | 8 | `Interfaces/IUserService.cs` | `Services/UserService.cs` |
| 67% | 5 | `DTOs/ProjectHistoryDto.cs.cs` | `Mappers/ProjectHistoryMapper.cs` |
| 67% | 4 | `DTOs/UserDto.cs` | `Mappers/UserMapper.cs` |
| 62% | 18 | `Controllers/ProjectsController.cs` | `Interfaces/IProjectService.cs` |
| 62% | 4 | `Interfaces/IUserRepository.cs` | `Interfaces/IUserService.cs` |
| 60% | 6 | `Controllers/UsersController.cs` | `Interfaces/IUserService.cs` |
| 59% | 5 | `Controllers/ProjectMastersController.cs` | `Interfaces/IProjectMasterService.cs` |
| 58% | 26 | `Controllers/ProjectsController.cs` | `Services/ProjectService.cs` |
| 57% | 4 | `Controllers/DocumentsController.cs` | `Services/DocumentPermissionService.cs` |
| 56% | 5 | `Controllers/ProjectMastersController.cs` | `Services/ProjectMasterService.cs` |
| 55% | 21 | `Interfaces/IProjectService.cs` | `Services/ProjectService.cs` |
| 53% | 14 | `Mappers/ProjectMapper.cs` | `Repositories/ProjectRepository.cs` |
| 53% | 5 | `Interfaces/IUserRepository.cs` | `Repositories/UserRepository.cs` |
| 52% | 7 | `Controllers/UsersController.cs` | `Services/UserService.cs` |
| 50% | 5 | `DTOs/UpdateUserRequest.cs` | `Services/UserService.cs` |
| 50% | 4 | `Interfaces/INotificationService.cs` | `Services/NotificationService.cs` |
