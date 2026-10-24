using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddNewFieldsInTeleAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ConsentTerms_Version",
                table: "ConsentTerms");

            migrationBuilder.DropColumn(
                name: "IsTermDoctorAccepted",
                table: "TeleAppointments");

            migrationBuilder.DropColumn(
                name: "IsTermPatientAccepted",
                table: "TeleAppointments");

            migrationBuilder.AddColumn<long>(
                name: "PatientConsentId",
                table: "TeleAppointments",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ConsentTerms",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_TeleAppointments_PatientConsentId",
                table: "TeleAppointments",
                column: "PatientConsentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsentTerms_Type_Version",
                table: "ConsentTerms",
                columns: new[] { "Type", "Version" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TeleAppointments_UserConsents_PatientConsentId",
                table: "TeleAppointments",
                column: "PatientConsentId",
                principalTable: "UserConsents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeleAppointments_UserConsents_PatientConsentId",
                table: "TeleAppointments");

            migrationBuilder.DropIndex(
                name: "IX_TeleAppointments_PatientConsentId",
                table: "TeleAppointments");

            migrationBuilder.DropIndex(
                name: "IX_ConsentTerms_Type_Version",
                table: "ConsentTerms");

            migrationBuilder.DropColumn(
                name: "PatientConsentId",
                table: "TeleAppointments");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ConsentTerms");

            migrationBuilder.AddColumn<bool>(
                name: "IsTermDoctorAccepted",
                table: "TeleAppointments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsTermPatientAccepted",
                table: "TeleAppointments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_ConsentTerms_Version",
                table: "ConsentTerms",
                column: "Version");
        }
    }
}
