using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentSignatureUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DocumentSignatures_MedicalRecordId",
                table: "DocumentSignatures");

            migrationBuilder.DropIndex(
                name: "IX_DocumentSignatures_PrescriptionId",
                table: "DocumentSignatures");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_MedicalRecordId",
                table: "DocumentSignatures",
                column: "MedicalRecordId",
                unique: true,
                filter: "\"MedicalRecordId\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_PrescriptionId",
                table: "DocumentSignatures",
                column: "PrescriptionId",
                unique: true,
                filter: "\"PrescriptionId\" IS NOT NULL AND \"DeletedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DocumentSignatures_MedicalRecordId",
                table: "DocumentSignatures");

            migrationBuilder.DropIndex(
                name: "IX_DocumentSignatures_PrescriptionId",
                table: "DocumentSignatures");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_MedicalRecordId",
                table: "DocumentSignatures",
                column: "MedicalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_PrescriptionId",
                table: "DocumentSignatures",
                column: "PrescriptionId");
        }
    }
}
