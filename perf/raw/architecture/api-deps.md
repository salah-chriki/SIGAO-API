# Backend layer dependencies (SIGAO-API)

191 files, 252 declared types. Lexical type references aggregated by folder.

| from | to | references |
|---|---|---:|
| (root) | Models | 3 |
| (root) | Services | 2 |
| (root) | Data | 2 |
| (root) | Middleware | 1 |
| (root) | Interfaces | 1 |
| (root) | Hubs | 1 |
| Attributes | Models | 3 |
| Controllers | DTOs | 30 |
| Controllers | Interfaces | 26 |
| Controllers | Models | 18 |
| Controllers | Mappers | 3 |
| Controllers | Utilities | 2 |
| Controllers | Services | 1 |
| Controllers | Exceptions | 1 |
| DTOs | Models | 28 |
| DTOs | Exceptions | 1 |
| Data | Models | 18 |
| Exceptions | DTOs | 1 |
| Extensions | Interfaces | 40 |
| Extensions | Services | 32 |
| Extensions | Repositories | 10 |
| Extensions | Models | 2 |
| Interfaces | DTOs | 49 |
| Interfaces | Models | 28 |
| Interfaces | Services | 1 |
| Mappers | Models | 26 |
| Mappers | DTOs | 20 |
| Middleware | Exceptions | 8 |
| Middleware | DTOs | 4 |
| Middleware | Models | 2 |
| Repositories | Models | 28 |
| Repositories | Data | 10 |
| Repositories | Interfaces | 10 |
| Repositories | Utilities | 5 |
| Repositories | DTOs | 1 |
| Services | Interfaces | 72 |
| Services | Models | 63 |
| Services | DTOs | 60 |
| Services | Mappers | 9 |
| Services | Data | 6 |
| Services | Exceptions | 2 |
| Services | Hubs | 1 |
| Services | Utilities | 1 |
| Utilities | DTOs | 6 |
| Utilities | Models | 4 |
| Utilities | Data | 2 |
| Utilities | Exceptions | 1 |
| Utilities | Interfaces | 1 |

## Edges that skip a layer

- **Services → Data**: AuditLogService.cs → AppDbContext; BidManager.cs → AppDbContext; MarketService.cs → AppDbContext; ProjectPropertiesService.cs → AppDbContext; ProjectService.cs → AppDbContext; UserPermissionService.cs → AppDbContext
- **Repositories → DTOs**: ProjectRepository.cs → ProjectKpiDto
