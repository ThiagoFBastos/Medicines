using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medicines.Migrations
{
    /// <inheritdoc />
    public partial class MultipleSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_medicines_Name",
                table: "medicines");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PillsCountedAt",
                table: "medicines",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""UPDATE medicines SET "PillsCountedAt" = "RegisteredDate";""");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "PillsCountedAt",
                table: "medicines",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "medicine_schedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uuid", nullable: false),
                    Time = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medicine_schedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_medicine_schedules_medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // The new table stores the local time, not UTC
            migrationBuilder.Sql("""
                INSERT INTO medicine_schedules ("Id", "MedicineId", "Time")
                SELECT gen_random_uuid(), "Id", date_trunc('minute', "ScheduledTime" AT TIME ZONE 'America/Sao_Paulo')::time
                FROM medicines;
                """);

            migrationBuilder.DropColumn(
                name: "ScheduledTime",
                table: "medicines");

            migrationBuilder.CreateIndex(
                name: "IX_medicines_UserId_Name",
                table: "medicines",
                columns: new[] { "UserId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_medicine_schedules_MedicineId_Time",
                table: "medicine_schedules",
                columns: new[] { "MedicineId", "Time" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScheduledTime",
                table: "medicines",
                type: "timestamp with time zone",
                nullable: true);

            // The previous model has a single time: keep the earliest one
            migrationBuilder.Sql("""
                UPDATE medicines m
                SET "ScheduledTime" = ((now() AT TIME ZONE 'America/Sao_Paulo')::date
                    + (SELECT MIN(s."Time") FROM medicine_schedules s WHERE s."MedicineId" = m."Id")) AT TIME ZONE 'America/Sao_Paulo';
                """);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ScheduledTime",
                table: "medicines",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.DropTable(
                name: "medicine_schedules");

            migrationBuilder.DropIndex(
                name: "IX_medicines_UserId_Name",
                table: "medicines");

            migrationBuilder.DropColumn(
                name: "PillsCountedAt",
                table: "medicines");

            migrationBuilder.CreateIndex(
                name: "IX_medicines_Name",
                table: "medicines",
                column: "Name",
                unique: true);
        }
    }
}
