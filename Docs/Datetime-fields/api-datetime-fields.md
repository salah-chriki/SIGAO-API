# API DateTime Inputs

This document lists DateTime fields that API clients can provide, based on controller request models and query parameters.

## Query parameters

- **GET /api/documents** (`DocumentSearchRequest`)
  - `DateFrom` (DateTime?)
  - `DateTo` (DateTime?)

## Request bodies

- **POST /api/projects** (`CreateProjectDto`)
  - `CreateDaoDto.ExpectedLaunchDate` (DateTime)
  - `CreateProjectHistoryDto.Timestamp` (DateTime, default `DateTime.UtcNow`)
  - `CreateProjectHistoryDto.ActionDate` (DateTime, default `DateTime.UtcNow`)

- **PATCH /api/projects/{id}** (`ProjectDto`)
  - `DaoDto.ExpectedLaunchDate` (DateTime)
  - `RevisionDto.Date` (DateTime)
  - `ProjectHistoryDto.Timestamp` (DateTime)
  - `ProjectHistoryDto.ActionDate` (DateTime)
  - `ProjectHistoryDto.EndDate` (DateTime?)
  - `BidDto.SubmissionDate` (DateTime)
  - `ContractDto.OsNotificationDate` (DateTime?) — via `ProjectDto.Markets[].Contract`
  - `ContractDto.OsEffectiveDate` (DateTime?) — via `ProjectDto.Markets[].Contract`

- **POST /api/projectmasters** (`ProjectMaster`)
  - `ExpectedLaunchDate` (DateTime)

- **PATCH /api/projectmasters/{id}** (`ProjectMaster`)
  - `ExpectedLaunchDate` (DateTime)

## Present in request models but ignored by update logic

These fields are part of request DTOs but are not read by the update logic today:

- `ProjectDto.CreatedAt` (DateTime)
- `ProjectDto.UpdatedAt` (DateTime)
- `MarketDto.CreatedAt` (DateTime)
- `MarketDto.UpdatedAt` (DateTime)
