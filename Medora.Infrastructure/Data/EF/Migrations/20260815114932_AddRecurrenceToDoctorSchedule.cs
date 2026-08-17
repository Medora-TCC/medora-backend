using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurrenceToDoctorSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId",
                table: "DoctorSchedules");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "DoctorSchedules",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "SpecificDate",
                table: "DoctorSchedules",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<int>(
                name: "SlotDurationMinutes",
                table: "DoctorSchedules",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<DateOnly>(
                name: "RecurrenceEndDate",
                table: "DoctorSchedules",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "RecurrenceStartDate",
                table: "DoctorSchedules",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WeekDay",
                table: "DoctorSchedules",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId_RuleType",
                table: "DoctorSchedules",
                columns: new[] { "DoctorId", "RuleType" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_DoctorSchedules_PontualOrRecurring",
                table: "DoctorSchedules",
                sql: "(\"SpecificDate\" IS NOT NULL AND \"WeekDay\" IS NULL AND \"RecurrenceStartDate\" IS NULL)\nOR\n(\"SpecificDate\" IS NULL AND \"WeekDay\" IS NOT NULL AND \"RecurrenceStartDate\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId_RuleType",
                table: "DoctorSchedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DoctorSchedules_PontualOrRecurring",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "RecurrenceEndDate",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "RecurrenceStartDate",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "WeekDay",
                table: "DoctorSchedules");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "DoctorSchedules",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "SpecificDate",
                table: "DoctorSchedules",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "SlotDurationMinutes",
                table: "DoctorSchedules",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId",
                table: "DoctorSchedules",
                column: "DoctorId");
        }
    }
}
