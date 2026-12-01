# SIGAO-API

ASP.NET Core 10 Web API (.NET 10 LTS), EF Core 10 on SQL Server, JWT auth (BCrypt passwords), Serilog, Swagger.
Builds with `AnalysisLevel=latest-recommended` and `EnforceCodeStyleInBuild=true`: analyzer and style warnings from
`.editorconfig` break the build, so fix them rather than suppress them.

## Commands

```bash
dotnet build                                            # also runs analyzers and code-style checks
dotnet test tests/Sigao.Api.Tests/Sigao.Api.Tests.csproj
dotnet test tests/Sigao.Api.Tests/Sigao.Api.Tests.csproj --filter "FullyQualifiedName~Projects"   # a subset
dotnet format --verify-no-changes                       # style check as CI does
dotnet tool restore                                     # local tools: dotnet-ef, dotnet-stryker
```

Run locally with `..\scripts\run-api.ps1` (port 5010, DB `SIGAO_DB_RUN` on `.\SQLEXPRESS`), or the `sigao-api`
preview server. `-Migrate` applies pending migrations first; `-MigrateOnly -DryRun` lists them.

## Layout

- `Controllers/` thin HTTP layer; `[Authorize]` on controllers plus `[RequireRole(...)]` (and `[RequirePermission]`) from `Attributes/`.
- `Services/` business logic (workflow stages, documents, alerts, notifications); `Repositories/` data access.
- `Data/AppDbContext.cs`, interceptors, backfills, `SeedData/`; `Migrations/` EF Core migrations.
- `DTOs/` API contract, `Mappers/` entity↔DTO, `Models/` entities, `Interfaces/` service contracts.
- `Middleware/`, `Exceptions/` (error responses as `ApiErrorResponse`), `Logging/`, `Health/`.
- `tests/Sigao.Api.Tests/` test project (Consultation, Documents, Infrastructure, Operations, Projects, Security).
- `Docs/` deployment, production readiness and datetime-field conventions.

## Conventions

- Every new endpoint must sit under `[Authorize]` and, where it is role-specific, `[RequireRole(...)]`; check the user's project access for per-project data.
- Tests are xUnit with `Microsoft.AspNetCore.Mvc.Testing` and Verify snapshots.
- Dates: follow `Docs/Datetime-fields/` for which fields are UTC instants and which are calendar dates.
- DTO changes are API contract changes: update the SIGAO-3 types in the same work (see the workspace CLAUDE.md).
- Migrations: create them with `dotnet ef migrations add <Name>`, review `Up` and `Down`, never hand-edit
  `*.Designer.cs` or `AppDbContextModelSnapshot.cs`, never edit a migration that has already been applied.

## Do not edit

`.env`, `bin/`, `obj/`, `logs/`, `uploads/`, generated migration designer and snapshot files.
