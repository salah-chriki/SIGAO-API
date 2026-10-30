using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class AddOsDatesToContract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OsEffectiveDate",
                table: "MarketContracts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OsNotificationDate",
                table: "MarketContracts",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OsEffectiveDate",
                table: "MarketContracts");

            migrationBuilder.DropColumn(
                name: "OsNotificationDate",
                table: "MarketContracts");
        }
    }
}
