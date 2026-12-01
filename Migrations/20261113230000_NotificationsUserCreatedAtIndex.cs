using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using sigao.api.Data;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// The notification bell reads a user's notifications as narrow rows (project, read flag, date) before filtering them
    /// by access (perf/round-4): this index answers that without a key lookup per row. It leads with UserId, so it also
    /// serves the foreign key and replaces IX_Notifications_UserId. Written by hand (the local dotnet-ef tool would not
    /// restore); the model snapshot was updated to match.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261113230000_NotificationsUserCreatedAtIndex")]
    public partial class NotificationsUserCreatedAtIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true })
                .Annotation("SqlServer:Include", new[] { "ProjectId", "IsRead" });

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_CreatedAt",
                table: "Notifications");
        }
    }
}
