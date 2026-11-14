using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using sigao.api.Data;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Optimistic concurrency on dossiers (production-readiness audit 2026-11-14): Projects.RowVersion is a SQL Server
    /// rowversion, which the database fills for every existing row when the column is added and changes on every
    /// write. Additive: no existing data is touched or rewritten by the application. Written by hand (the local
    /// dotnet-ef tool would not restore); the model snapshot was updated to match.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261114180000_ProjectsRowVersion")]
    public partial class ProjectsRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Projects",
                type: "rowversion",
                rowVersion: true,
                nullable: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Projects");
        }
    }
}
