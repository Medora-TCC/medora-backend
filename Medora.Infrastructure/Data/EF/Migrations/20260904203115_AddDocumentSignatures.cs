using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentSignatures : Migration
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

            migrationBuilder.DropIndex(
                name: "IX_Prescriptions_DocumentHash",
                table: "Prescriptions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DocumentCategories",
                table: "DocumentCategories");

            migrationBuilder.DropColumn(
                name: "DocumentHash",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "PdfFilePath",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "SignatureType",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "SignedAt",
                table: "Prescriptions");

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

            migrationBuilder.AddColumn<Guid>(
                name: "PublicId",
                table: "Prescriptions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "SecretCode",
                table: "Prescriptions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Backfill antes do índice único: sem isso, toda linha existente fica com o mesmo
            // Guid.Empty e a criação de IX_Prescriptions_PublicId viola unicidade, abortando a
            // migration no meio e deixando o schema pela metade.
            migrationBuilder.Sql(@"UPDATE ""Prescriptions"" SET ""PublicId"" = gen_random_uuid() WHERE ""PublicId"" = '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql(@"UPDATE ""Prescriptions"" SET ""SecretCode"" = upper(substr(md5(random()::text), 1, 8)) WHERE ""SecretCode"" = '';");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DocumentMetadata",
                table: "DocumentMetadata",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "DocumentSignatures",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MedicalRecordId = table.Column<long>(type: "bigint", nullable: true),
                    PrescriptionId = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SignatureType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BucketName = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    UnsignedObjectKey = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    UnsignedHash = table.Column<string>(type: "char(64)", nullable: false),
                    SignedObjectKey = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    SignedHash = table.Column<string>(type: "char(64)", nullable: true),
                    ExternalEnvelopeId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "text", nullable: true),
                    FrozenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AssertedSignerAttributesJson = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentSignatures", x => x.Id);
                    table.CheckConstraint("CK_DocumentSignatures_ExactlyOneDocument", "(\"MedicalRecordId\" IS NOT NULL AND \"PrescriptionId\" IS NULL)\n                  OR (\"MedicalRecordId\" IS NULL AND \"PrescriptionId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_DocumentSignatures_MedicalRecords_MedicalRecordId",
                        column: x => x.MedicalRecordId,
                        principalTable: "MedicalRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentSignatures_Prescriptions_PrescriptionId",
                        column: x => x.PrescriptionId,
                        principalTable: "Prescriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Prescriptions_PublicId",
                table: "Prescriptions",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_ExternalEnvelopeId",
                table: "DocumentSignatures",
                column: "ExternalEnvelopeId",
                unique: true,
                filter: "\"ExternalEnvelopeId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_IdempotencyKey",
                table: "DocumentSignatures",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_MedicalRecordId",
                table: "DocumentSignatures",
                column: "MedicalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_PrescriptionId",
                table: "DocumentSignatures",
                column: "PrescriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_Status",
                table: "DocumentSignatures",
                column: "Status");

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

            migrationBuilder.DropTable(
                name: "DocumentSignatures");

            migrationBuilder.DropIndex(
                name: "IX_Prescriptions_PublicId",
                table: "Prescriptions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DocumentMetadata",
                table: "DocumentMetadata");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "SecretCode",
                table: "Prescriptions");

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

            migrationBuilder.AddColumn<string>(
                name: "DocumentHash",
                table: "Prescriptions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PdfFilePath",
                table: "Prescriptions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SignatureType",
                table: "Prescriptions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SignedAt",
                table: "Prescriptions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddPrimaryKey(
                name: "PK_DocumentCategories",
                table: "DocumentCategories",
                column: "Id");

            // Mesmo vício do Up(): defaultValue: "" deixaria todas as linhas com o mesmo
            // DocumentHash, e o índice único abaixo abortaria o Down() no meio. Um valor
            // distinto por linha (Id entra no hash) evita a colisão.
            migrationBuilder.Sql(@"UPDATE ""Prescriptions"" SET ""DocumentHash"" = md5(random()::text || ""Id""::text) WHERE ""DocumentHash"" = '';");

            migrationBuilder.CreateIndex(
                name: "IX_Prescriptions_DocumentHash",
                table: "Prescriptions",
                column: "DocumentHash",
                unique: true);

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
