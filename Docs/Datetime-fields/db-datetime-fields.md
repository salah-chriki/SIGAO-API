# DB DateTime Fields

This list is based on `AppDbContext` DbSets and entity models. It includes DateTime fields that persist in the database.

## Shared BaseEntity columns

All entities that inherit `BaseEntity` persist:
- `CreatedAt` (DateTime)
- `UpdatedAt` (DateTime)

**Entities inheriting `BaseEntity`:** Direction, Division, User, ProjectMaster, Project, Dao, Lot, Bid, Revision, Market, ProjectHistory, Notification, Document, UserProjectAccess, UserPermission.

## Entity-specific DateTime columns

- **AuditLog**: `Timestamp` (DateTime)
- **User**: `LastLoginAt` (DateTime?), `LockedUntil` (DateTime?), `PasswordLastChangedAt` (DateTime?), `PasswordResetTokenExpiry` (DateTime?)
- **ProjectMaster**: `ExpectedLaunchDate` (DateTime)
- **Dao**: `ExpectedLaunchDate` (DateTime)
- **Bid**: `SubmissionDate` (DateTime)
- **Revision**: `Date` (DateTime)
- **ProjectHistory**: `Timestamp` (DateTime), `ActionDate` (DateTime), `EndDate` (DateTime?)
- **MarketContracts** (owned type `Market.Contract`): `OsNotificationDate` (DateTime?), `OsEffectiveDate` (DateTime?)

## Not persisted in DB

Examples of DateTime fields **not** persisted in the database:
- DTO properties (request/response models)
- `DocumentCacheOptions.CachedAt`
- `ProgressTrackingService.UploadSession` timestamps
