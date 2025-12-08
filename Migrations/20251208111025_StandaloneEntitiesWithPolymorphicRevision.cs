using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class StandaloneEntitiesWithPolymorphicRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Revisions_Daos_DaoId",
                table: "Revisions");

            migrationBuilder.DropIndex(
                name: "IX_Revisions_DaoId",
                table: "Revisions");

            migrationBuilder.DropColumn(
                name: "DaoId",
                table: "Revisions");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "Revisions",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "ReviewableId",
                table: "Revisions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReviewableType",
                table: "Revisions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Revisions_ReviewableType_ReviewableId",
                table: "Revisions",
                columns: new[] { "ReviewableType", "ReviewableId" });

            migrationBuilder.CreateIndex(
                name: "IX_Revisions_UserId",
                table: "Revisions",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Revisions_Users_UserId",
                table: "Revisions",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Revisions_Users_UserId",
                table: "Revisions");

            migrationBuilder.DropIndex(
                name: "IX_Revisions_ReviewableType_ReviewableId",
                table: "Revisions");

            migrationBuilder.DropIndex(
                name: "IX_Revisions_UserId",
                table: "Revisions");

            migrationBuilder.DropColumn(
                name: "ReviewableId",
                table: "Revisions");

            migrationBuilder.DropColumn(
                name: "ReviewableType",
                table: "Revisions");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "Revisions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<string>(
                name: "DaoId",
                table: "Revisions",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Revisions_DaoId",
                table: "Revisions",
                column: "DaoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Revisions_Daos_DaoId",
                table: "Revisions",
                column: "DaoId",
                principalTable: "Daos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
