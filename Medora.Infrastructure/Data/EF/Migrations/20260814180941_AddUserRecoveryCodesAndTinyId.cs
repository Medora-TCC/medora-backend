using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRecoveryCodesAndTinyId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TwoFactorSecretKey",
                table: "Users",
                newName: "TotpSecret");

            migrationBuilder.AddColumn<string>(
                name: "MeetingCode",
                table: "TeleAppointments",
                type: "varchar(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "UserRecoveryCodes",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRecoveryCodes", x => new { x.UserId, x.Code });
                    table.ForeignKey(
                        name: "FK_UserRecoveryCodes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeleAppointments_MeetingCode",
                table: "TeleAppointments",
                column: "MeetingCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRecoveryCodes_UserId",
                table: "UserRecoveryCodes",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserRecoveryCodes");

            migrationBuilder.DropIndex(
                name: "IX_TeleAppointments_MeetingCode",
                table: "TeleAppointments");

            migrationBuilder.DropColumn(
                name: "MeetingCode",
                table: "TeleAppointments");

            migrationBuilder.RenameColumn(
                name: "TotpSecret",
                table: "Users",
                newName: "TwoFactorSecretKey");
        }
    }
}
