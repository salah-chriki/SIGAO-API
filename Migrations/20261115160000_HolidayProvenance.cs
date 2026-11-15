using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using sigao.api.Data;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Where each holiday comes from (« Jours fériés » rework, 2026-11-15): kind (fixed / religious / other), status
    /// (confirmed / provisional), source, the group whose days move together, the Umm al-Qura estimate and who confirmed
    /// it. Additive: existing rows become « other, confirmed », which is what a hand-added day was. Written by hand; the
    /// model snapshot was updated to match.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261115160000_HolidayProvenance")]
    public partial class HolidayProvenance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "Kind", table: "Holidays", type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "other");
            migrationBuilder.AddColumn<string>(name: "Status", table: "Holidays", type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "confirmed");
            migrationBuilder.AddColumn<string>(name: "Source", table: "Holidays", type: "nvarchar(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "GroupKey", table: "Holidays", type: "nvarchar(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<int>(name: "DayIndex", table: "Holidays", type: "int", nullable: false, defaultValue: 1);
            migrationBuilder.AddColumn<DateTime>(name: "EstimatedDate", table: "Holidays", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ConfirmedAt", table: "Holidays", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ConfirmedById", table: "Holidays", type: "nvarchar(max)", nullable: true);
            migrationBuilder.CreateIndex(name: "IX_Holidays_GroupKey", table: "Holidays", column: "GroupKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_Holidays_GroupKey", table: "Holidays");
            foreach (var column in new[] { "Kind", "Status", "Source", "GroupKey", "DayIndex", "EstimatedDate", "ConfirmedAt", "ConfirmedById" })
                migrationBuilder.DropColumn(name: column, table: "Holidays");
        }
    }
}
