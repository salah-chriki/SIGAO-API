using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class AddDirectionIdAndDivisionIdToProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DirectionId",
                table: "Projects",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DivisionId",
                table: "Projects",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_DirectionId",
                table: "Projects",
                column: "DirectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_DivisionId",
                table: "Projects",
                column: "DivisionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Directions_DirectionId",
                table: "Projects",
                column: "DirectionId",
                principalTable: "Directions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Divisions_DivisionId",
                table: "Projects",
                column: "DivisionId",
                principalTable: "Divisions",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Directions_DirectionId",
                table: "Projects");

            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Divisions_DivisionId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_DirectionId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_DivisionId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "DirectionId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "DivisionId",
                table: "Projects");
        }
    }
}
