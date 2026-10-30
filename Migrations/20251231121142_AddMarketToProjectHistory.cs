using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketToProjectHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MarketId",
                table: "ProjectHistories",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectHistories_MarketId",
                table: "ProjectHistories",
                column: "MarketId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectHistories_Markets_MarketId",
                table: "ProjectHistories",
                column: "MarketId",
                principalTable: "Markets",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectHistories_Markets_MarketId",
                table: "ProjectHistories");

            migrationBuilder.DropIndex(
                name: "IX_ProjectHistories_MarketId",
                table: "ProjectHistories");

            migrationBuilder.DropColumn(
                name: "MarketId",
                table: "ProjectHistories");
        }
    }
}
