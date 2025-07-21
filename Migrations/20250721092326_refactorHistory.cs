using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class refactorHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectHistories_Users_UserId",
                table: "ProjectHistories");

            migrationBuilder.DropIndex(
                name: "IX_ProjectHistories_UserId",
                table: "ProjectHistories");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "ProjectHistories");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "ProjectHistories");

            migrationBuilder.RenameColumn(
                name: "Details",
                table: "ProjectHistories",
                newName: "User");

            // 1. Drop the primary key constraint
            migrationBuilder.DropPrimaryKey(
                name: "PK_ProjectHistories",
                table: "ProjectHistories");

            // 2. Drop the old Id column
            migrationBuilder.DropColumn(
                name: "Id",
                table: "ProjectHistories");

            // 3. Add the new string Id column
            migrationBuilder.AddColumn<string>(
                name: "Id",
                table: "ProjectHistories",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            // 4. Re-add the primary key constraint
            migrationBuilder.AddPrimaryKey(
                name: "PK_ProjectHistories",
                table: "ProjectHistories",
                column: "Id");

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "ProjectHistories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Stage",
                table: "ProjectHistories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "Timestamp",
                table: "ProjectHistories",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Role",
                table: "ProjectHistories");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "ProjectHistories");

            migrationBuilder.DropColumn(
                name: "Timestamp",
                table: "ProjectHistories");

            migrationBuilder.RenameColumn(
                name: "User",
                table: "ProjectHistories",
                newName: "Details");

            migrationBuilder.AlterColumn<string>(
                name: "Id",
                table: "ProjectHistories",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int")
                .OldAnnotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDate",
                table: "ProjectHistories",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "ProjectHistories",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectHistories_UserId",
                table: "ProjectHistories",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectHistories_Users_UserId",
                table: "ProjectHistories",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
