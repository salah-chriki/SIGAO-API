using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using sigao.api.Data;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Server-side end of a session (security audit 2026-11-14): tokens issued before Users.SessionsValidFrom are
    /// refused, and the column is set on sign-out and on every password change or reset. Null (every existing row)
    /// keeps today's behaviour. Written by hand (the local dotnet-ef tool would not restore); the model snapshot was
    /// updated to match.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261114090000_SessionsValidFrom")]
    public partial class SessionsValidFrom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SessionsValidFrom",
                table: "Users",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SessionsValidFrom",
                table: "Users");
        }
    }
}
