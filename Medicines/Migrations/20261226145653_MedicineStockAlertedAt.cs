using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medicines.Migrations
{
    /// <inheritdoc />
    public partial class MedicineStockAlertedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StockAlertedAt",
                table: "medicines",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StockAlertedAt",
                table: "medicines");
        }
    }
}
