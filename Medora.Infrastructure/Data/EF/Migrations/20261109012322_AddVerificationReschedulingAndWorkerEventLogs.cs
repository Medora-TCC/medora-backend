using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddVerificationReschedulingAndWorkerEventLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FirstInconclusiveVerificationAt",
                table: "Doctors",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InconclusiveVerificationAttempts",
                table: "Doctors",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextVerificationAttemptAt",
                table: "Doctors",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkerEventLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Level = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DoctorId = table.Column<Guid>(type: "uuid", nullable: true),
                    CorrelationId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DeliveryTag = table.Column<decimal>(type: "numeric(20,0)", nullable: true),
                    RetryCount = table.Column<int>(type: "integer", nullable: true),
                    DurationMs = table.Column<long>(type: "bigint", nullable: true),
                    ErrorType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    StackTrace = table.Column<string>(type: "text", nullable: true),
                    Properties = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkerEventLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkerEventLogs_CorrelationId",
                table: "WorkerEventLogs",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkerEventLogs_CreatedAt",
                table: "WorkerEventLogs",
                column: "CreatedAt",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_WorkerEventLogs_DoctorId",
                table: "WorkerEventLogs",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkerEventLogs_EventType_CreatedAt",
                table: "WorkerEventLogs",
                columns: new[] { "EventType", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkerEventLogs");

            migrationBuilder.DropColumn(
                name: "FirstInconclusiveVerificationAt",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "InconclusiveVerificationAttempts",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "NextVerificationAttemptAt",
                table: "Doctors");
        }
    }
}
