using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medicines.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleRemindedUntil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RemindedUntil",
                table: "medicine_schedules",
                type: "timestamp with time zone",
                nullable: true);

            // Existing times start from now, so the update doesn't send old reminders
            migrationBuilder.Sql("""UPDATE medicine_schedules SET "RemindedUntil" = now();""");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "RemindedUntil",
                table: "medicine_schedules",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RemindedUntil",
                table: "medicine_schedules");
        }
    }
}
