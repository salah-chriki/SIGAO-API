---
name: new-migration
description: Create, review and apply an EF Core migration for SIGAO-API after a model change.
argument-hint: "<MigrationName>"
disable-model-invocation: true
---

# New EF Core migration

Paths below are relative to `SIGAO-API/`. Run every command from that folder.

1. **Precheck.** `dotnet tool restore`, then `dotnet build --nologo -v q` (must pass). Confirm the model change in
   `Models/` and any configuration in `Data/AppDbContext.cs` is complete. Name: `$ARGUMENTS` in PascalCase; ask
   for one if empty.
2. **Generate.** `dotnet ef migrations add $ARGUMENTS`. Never write the `.Designer.cs` or the model snapshot by hand
   (a hook blocks it). If the result is wrong, `dotnet ef migrations remove` (only while it is unapplied), fix the
   model and generate again.
3. **Review `Up` and `Down`** and report:
   - Data loss: `DropColumn`, `DropTable`, `AlterColumn` that narrows a type or makes a column non-nullable on a table
     with rows (needs a `defaultValue` or a backfill `Sql(...)` before the change).
   - Renames generated as drop + add: replace with `RenameColumn` / `RenameTable` to keep data.
   - Indexes and foreign keys match the intended queries; unique indexes will not fail on existing duplicates.
   - Date columns follow `Docs/Datetime-fields/` (UTC instant vs calendar date).
   - `Down` really reverses `Up`.
4. **Apply locally.** `..\scripts\run-api.ps1 -MigrateOnly -DryRun` to list pending migrations, then
   `..\scripts\run-api.ps1 -MigrateOnly` to apply to `SIGAO_DB_RUN`. Stop the `sigao-api` preview server first if it
   is running (locked `bin/`).
5. **Verify.** `dotnet build` and `dotnet test tests/Sigao.Api.Tests/Sigao.Api.Tests.csproj`. If a DTO changed with
   the model, run the `api-contract-checker` agent and update SIGAO-3 in the same piece of work.

Once a migration is committed, treat it as applied: change the schema with a new migration, not by editing it.
