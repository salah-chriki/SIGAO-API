using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDaoIdFromProject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Daos_DaoId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_DaoId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "DaoId",
                table: "Projects");
            
            migrationBuilder.AlterColumn<string>(
                name: "ProjectId",
                table: "Daos",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Daos_ProjectId",
                table: "Daos",
                column: "ProjectId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Daos_Projects_ProjectId",
                table: "Daos",
                column: "ProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Daos_Projects_ProjectId",
                table: "Daos");

            migrationBuilder.DropIndex(
                name: "IX_Daos_ProjectId",
                table: "Daos");

            migrationBuilder.AddColumn<string>(
                name: "DaoId",
                table: "Projects",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProjectId",
                table: "Daos",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_DaoId",
                table: "Projects",
                column: "DaoId",
                unique: true,
                filter: "[DaoId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Daos_DaoId",
                table: "Projects",
                column: "DaoId",
                principalTable: "Daos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
