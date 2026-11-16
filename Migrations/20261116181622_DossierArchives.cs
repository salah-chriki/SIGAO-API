using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Document versions, step 4 (2026-11-16): one archive record per dossier, written when contractualisation ends,
    /// with the frozen manifest and its SHA-256, the retention category and the legal hold. Schema only: dossiers already
    /// past contractualisation are archived by DossierArchiveBackfill on `--migrate`.
    /// </summary>
    public partial class DossierArchives : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DossierArchives",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProjectId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FrozenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FrozenBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FrozenFromStage = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    FrozenToStage = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RetentionCategory = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Manifest = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ManifestSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Backfilled = table.Column<bool>(type: "bit", nullable: false),
                    LegalHold = table.Column<bool>(type: "bit", nullable: false),
                    LegalHoldReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LegalHoldBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    LegalHoldAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DossierArchives", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DossierArchives_ProjectId",
                table: "DossierArchives",
                column: "ProjectId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DossierArchives");
        }
    }
}
