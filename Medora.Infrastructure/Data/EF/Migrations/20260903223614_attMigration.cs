using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class attMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentCategories_Doctors_DoctorId",
                table: "DocumentCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentCategories_Patients_PatientId",
                table: "DocumentCategories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DocumentCategories",
                table: "DocumentCategories");

            migrationBuilder.RenameTable(
                name: "DocumentCategories",
                newName: "DocumentMetadata");

            migrationBuilder.RenameIndex(
                name: "IX_DocumentCategories_PatientId",
                table: "DocumentMetadata",
                newName: "IX_DocumentMetadata_PatientId");

            migrationBuilder.RenameIndex(
                name: "IX_DocumentCategories_DoctorId",
                table: "DocumentMetadata",
                newName: "IX_DocumentMetadata_DoctorId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DocumentMetadata",
                table: "DocumentMetadata",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentMetadata_Doctors_DoctorId",
                table: "DocumentMetadata",
                column: "DoctorId",
                principalTable: "Doctors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentMetadata_Patients_PatientId",
                table: "DocumentMetadata",
                column: "PatientId",
                principalTable: "Patients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentMetadata_Doctors_DoctorId",
                table: "DocumentMetadata");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentMetadata_Patients_PatientId",
                table: "DocumentMetadata");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DocumentMetadata",
                table: "DocumentMetadata");

            migrationBuilder.RenameTable(
                name: "DocumentMetadata",
                newName: "DocumentCategories");

            migrationBuilder.RenameIndex(
                name: "IX_DocumentMetadata_PatientId",
                table: "DocumentCategories",
                newName: "IX_DocumentCategories_PatientId");

            migrationBuilder.RenameIndex(
                name: "IX_DocumentMetadata_DoctorId",
                table: "DocumentCategories",
                newName: "IX_DocumentCategories_DoctorId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DocumentCategories",
                table: "DocumentCategories",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentCategories_Doctors_DoctorId",
                table: "DocumentCategories",
                column: "DoctorId",
                principalTable: "Doctors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentCategories_Patients_PatientId",
                table: "DocumentCategories",
                column: "PatientId",
                principalTable: "Patients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
