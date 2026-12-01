using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Document versions, step 3 (2026-11-16): per-version review decisions (DocumentReviews, append-only, one row per
    /// decision on a version at a review stage) and the points they raise (ReviewFindings: motifs, réserves, missing
    /// pieces, with the editor's answer). Additive; no data written.
    /// </summary>
    public partial class DocumentReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentReviews",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    DocumentId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ProjectId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ReviewerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReviewerName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ReviewerRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentReviews", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReviewFindings",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ReviewId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ProjectId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DocumentId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VersionNumber = table.Column<int>(type: "int", nullable: true),
                    MissingCategory = table.Column<int>(type: "int", nullable: true),
                    Stage = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Response = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RespondedWithVersion = table.Column<int>(type: "int", nullable: true),
                    RespondedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewFindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewFindings_DocumentReviews_ReviewId",
                        column: x => x.ReviewId,
                        principalTable: "DocumentReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReviews_Document_Version_Stage",
                table: "DocumentReviews",
                columns: new[] { "DocumentId", "VersionNumber", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReviews_ProjectId",
                table: "DocumentReviews",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewFindings_DocumentId",
                table: "ReviewFindings",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewFindings_ProjectId",
                table: "ReviewFindings",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewFindings_ReviewId",
                table: "ReviewFindings",
                column: "ReviewId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReviewFindings");

            migrationBuilder.DropTable(
                name: "DocumentReviews");
        }
    }
}
