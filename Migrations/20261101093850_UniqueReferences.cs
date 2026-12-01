using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Unique DAO and market references (audit R17). The application refuses a duplicate on every write; this adds
    /// the database guarantee as filtered unique indexes, but only where the existing data allows it. Existing
    /// duplicates are business records that someone has to arbitrate, so they are never renamed here: list them with
    /// Docs/duplicate-references.sql, fix them, and re-run this SQL (or roll back to the previous migration and
    /// update again). The indexes are raw SQL, not in the EF model, so model diffs never try to recreate them.
    /// </summary>
    public partial class UniqueReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // nvarchar(max) cannot be an index key: a reference is a short "05/2025", so it gets a bounded type first
            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                table: "Daos",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                table: "Markets",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.Sql(@"
IF EXISTS (SELECT Reference FROM Daos WHERE Reference IS NOT NULL AND Reference <> N'' GROUP BY Reference HAVING COUNT(*) > 1)
    PRINT 'UX_Daos_Reference NOT created: duplicate DAO references exist (see Docs/duplicate-references.sql).';
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Daos_Reference')
    EXEC(N'CREATE UNIQUE INDEX UX_Daos_Reference ON Daos(Reference) WHERE Reference IS NOT NULL AND Reference <> N''''');");

            migrationBuilder.Sql(@"
IF EXISTS (SELECT Reference FROM Markets WHERE Reference IS NOT NULL AND Reference <> N'' GROUP BY Reference HAVING COUNT(*) > 1)
    PRINT 'UX_Markets_Reference NOT created: duplicate market references exist (see Docs/duplicate-references.sql).';
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Markets_Reference')
    EXEC(N'CREATE UNIQUE INDEX UX_Markets_Reference ON Markets(Reference) WHERE Reference IS NOT NULL AND Reference <> N''''');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Daos_Reference') DROP INDEX UX_Daos_Reference ON Daos;");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Markets_Reference') DROP INDEX UX_Markets_Reference ON Markets;");

            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                table: "Markets",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                table: "Daos",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);
        }
    }
}
