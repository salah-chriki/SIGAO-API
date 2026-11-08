using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class ProjectMastersCreatedAtCoveringIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ProjectMasters_CreatedAt",
                table: "ProjectMasters",
                column: "CreatedAt",
                descending: new bool[0])
                .Annotation("SqlServer:Include", new[] { "Identifier", "Title", "Description", "DivisionId", "Priority", "ExpectedLaunchDate", "Nature", "PassationMode", "IsPpm", "UpdatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectMasters_CreatedAt",
                table: "ProjectMasters");
        }
    }
}
