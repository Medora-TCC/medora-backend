using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddManualSigning : Migration
    {
        /// <summary>
        /// Deriva a validade em dias das receitas já emitidas a partir de CreatedAt e ExpirationDate.
        /// </summary>
        public const string BackfillValidForDaysSql = @"
UPDATE ""Prescriptions""
SET ""ValidForDays"" = GREATEST(1, ROUND(EXTRACT(EPOCH FROM (""ExpirationDate"" - ""CreatedAt"")) / 86400)::int)
WHERE ""ValidForDays"" = 0;";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ValidForDays",
                table: "Prescriptions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(BackfillValidForDaysSql);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "QueuedAt",
                table: "DocumentSignatures",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ValidForDays",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "QueuedAt",
                table: "DocumentSignatures");
        }
    }
}
