# Backend layer dependencies (SIGAO-API)

193 files, 267 declared types. Lexical type references aggregated by folder.

| from | to | references |
|---|---|---:|
| (root) | Data | 2 |
| (root) | Services | 2 |
| (root) | Interfaces | 1 |
| (root) | tests | 1 |
| (root) | Middleware | 1 |
| Attributes | Models | 3 |
| Controllers | DTOs | 33 |
| Controllers | Interfaces | 31 |
| Controllers | Models | 19 |
| Controllers | Services | 4 |
| Controllers | Exceptions | 3 |
| Controllers | Mappers | 3 |
| Controllers | Utilities | 2 |
| Controllers | tests | 1 |
| DTOs | Models | 26 |
| DTOs | Exceptions | 1 |
| Data | Models | 19 |
| Exceptions | DTOs | 1 |
| Extensions | Interfaces | 32 |
| Extensions | Services | 27 |
| Extensions | Repositories | 9 |
| Extensions | Models | 2 |
| Interfaces | DTOs | 52 |
| Interfaces | Models | 28 |
| Interfaces | Services | 1 |
| Mappers | Models | 26 |
| Mappers | DTOs | 21 |
| Middleware | Exceptions | 8 |
| Middleware | DTOs | 4 |
| Middleware | tests | 1 |
| Models | tests | 1 |
| Repositories | Models | 31 |
| Repositories | DTOs | 11 |
| Repositories | Interfaces | 10 |
| Repositories | Data | 10 |
| Repositories | Utilities | 5 |
| Services | Models | 75 |
| Services | Interfaces | 69 |
| Services | DTOs | 67 |
| Services | Mappers | 9 |
| Services | Data | 6 |
| Services | Exceptions | 6 |
| Services | tests | 1 |
| Services | Utilities | 1 |
| Utilities | DTOs | 4 |
| Utilities | Models | 3 |
| Utilities | tests | 1 |
| Utilities | Exceptions | 1 |
| Utilities | Interfaces | 1 |
| Utilities | Data | 1 |
| tests | Models | 22 |
| tests | Data | 2 |
| tests | Interfaces | 2 |
| tests | (root) | 2 |
| tests | DTOs | 1 |
| tests | Services | 1 |

## Edges that skip a layer

- **Services → Data**: BidManager.cs → AppDbContext; DossierService.cs → AppDbContext; MarketService.cs → AppDbContext; ProjectPropertiesService.cs → AppDbContext; ProjectService.cs → AppDbContext; UserPermissionService.cs → AppDbContext
- **Repositories → DTOs**: ProjectRepository.cs → DashboardContractDto; ProjectRepository.cs → DashboardDaoDto; ProjectRepository.cs → DashboardHistoryDto; ProjectRepository.cs → DashboardIdDto; ProjectRepository.cs → DashboardMarketDto; ProjectRepository.cs → DashboardProjectDto; ProjectRepository.cs → PendingActionContractDto; ProjectRepository.cs → PendingActionMarketDto; ProjectRepository.cs → PendingActionProjectDto; ProjectRepository.cs → ProjectKpiDto; ProjectRepository.cs → ProjectSummaryRow
