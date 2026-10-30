using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class UserProjectAccessCascadeOnUserDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserProjectAccess_Users_UserId",
                table: "UserProjectAccess");

            migrationBuilder.AddForeignKey(
                name: "FK_UserProjectAccess_Users_UserId",
                table: "UserProjectAccess",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserProjectAccess_Users_UserId",
                table: "UserProjectAccess");

            migrationBuilder.AddForeignKey(
                name: "FK_UserProjectAccess_Users_UserId",
                table: "UserProjectAccess",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
