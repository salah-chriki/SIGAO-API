using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class AddDaoInheritedFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Nature",
                table: "Daos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PassationMode",
                table: "Daos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "Daos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Nature",
                table: "Daos");

            migrationBuilder.DropColumn(
                name: "PassationMode",
                table: "Daos");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Daos");
        }
    }
}
