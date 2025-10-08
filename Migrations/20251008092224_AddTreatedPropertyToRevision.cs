using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class AddTreatedPropertyToRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Treated",
                table: "DaoRevisions",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Treated",
                table: "DaoRevisions");
        }
    }
}
