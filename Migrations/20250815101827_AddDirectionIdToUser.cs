using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class AddDirectionIdToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DirectionId",
                table: "Users",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_DirectionId",
                table: "Users",
                column: "DirectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Directions_DirectionId",
                table: "Users",
                column: "DirectionId",
                principalTable: "Directions",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Directions_DirectionId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_DirectionId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DirectionId",
                table: "Users");
        }
    }
}
