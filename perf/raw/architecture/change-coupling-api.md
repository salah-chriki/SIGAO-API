# Change coupling — `SIGAO-API`

149 commits analysed (non-merge, since 2000-01-01); 7 bulk commits (> 30 files) skipped.
Pairs shown: shared commits ≥ 4 and degree ≥ 50%.

## Hotspots (most-revised files)

| revisions | file |
|---:|---|
| 37 | `Services/ProjectService.cs` |
| 23 | `Controllers/ProjectsController.cs` |
| 21 | `Repositories/ProjectRepository.cs` |
| 19 | `Mappers/ProjectMapper.cs` |
| 16 | `Data/AppDbContext.cs` |
| 16 | `Program.cs` |
| 14 | `Interfaces/IProjectService.cs` |
| 14 | `Repositories/UserRepository.cs` |
| 13 | `Services/UserService.cs` |
| 10 | `Controllers/UsersController.cs` |
| 10 | `Mappers/ProjectHistoryMapper.cs` |
| 9 | `Services/ProjectPropertiesService.cs` |
| 9 | `Services/NotificationService.cs` |
| 9 | `Models/ProjectHistory.cs` |
| 9 | `DTOs/ProjectDto.cs` |
| 9 | `appsettings.json` |
| 8 | `Extensions/ServiceCollectionExtensions.cs` |
| 8 | `Models/User.cs` |
| 8 | `Models/Project.cs` |
| 8 | `Controllers/ProjectMastersController.cs` |
| 8 | `.gitignore` |
| 7 | `DTOs/UserDto.cs` |
| 7 | `Controllers/NotificationsController.cs` |
| 7 | `Repositories/ProjectMasterRepository.cs` |
| 7 | `Controllers/AuthController.cs` |

## Coupled pairs

| degree | shared | file A | file B |
|---:|---:|---|---|
| 100% | 5 | `docs/Datetime-fields/api-datetime-fields.md` | `docs/Datetime-fields/backend-datetime-fields.md` |
| 100% | 5 | `docs/Datetime-fields/api-datetime-fields.md` | `docs/Datetime-fields/db-datetime-fields.md` |
| 100% | 5 | `docs/Datetime-fields/backend-datetime-fields.md` | `docs/Datetime-fields/db-datetime-fields.md` |
| 89% | 4 | `Interfaces/IProjectMasterService.cs` | `Services/ProjectMasterService.cs` |
| 73% | 4 | `Interfaces/IUserRepository.cs` | `Interfaces/IUserService.cs` |
| 67% | 5 | `DTOs/ProjectHistoryDto.cs.cs` | `Mappers/ProjectHistoryMapper.cs` |
| 67% | 4 | `DTOs/UserDto.cs` | `Mappers/UserMapper.cs` |
| 67% | 4 | `Controllers/ProjectMastersController.cs` | `Interfaces/IProjectMasterService.cs` |
| 63% | 6 | `Interfaces/IUserService.cs` | `Services/UserService.cs` |
| 62% | 4 | `Controllers/ProjectMastersController.cs` | `Services/ProjectMasterService.cs` |
| 60% | 12 | `Mappers/ProjectMapper.cs` | `Repositories/ProjectRepository.cs` |
| 59% | 11 | `Controllers/ProjectsController.cs` | `Interfaces/IProjectService.cs` |
| 53% | 5 | `Interfaces/IUserRepository.cs` | `Repositories/UserRepository.cs` |
| 51% | 13 | `Interfaces/IProjectService.cs` | `Services/ProjectService.cs` |
| 50% | 15 | `Controllers/ProjectsController.cs` | `Services/ProjectService.cs` |
| 50% | 6 | `Data/AppDbContext.cs` | `Models/User.cs` |
| 50% | 6 | `Data/AppDbContext.cs` | `Models/Project.cs` |
| 50% | 4 | `Controllers/UsersController.cs` | `Interfaces/IUserService.cs` |
| 50% | 4 | `Controllers/NotificationsController.cs` | `Services/NotificationService.cs` |
