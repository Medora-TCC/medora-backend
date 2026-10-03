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
            migrationBuilder.DropIndex(
                name: "IX_Prescriptions_DocumentHash",
                table: "Prescriptions");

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

            migrationBuilder.Sql(@"UPDATE ""Prescriptions"" SET ""PublicId"" = gen_random_uuid() WHERE ""PublicId"" = '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql(@"UPDATE ""Prescriptions"" SET ""SecretCode"" = upper(substr(md5(random()::text), 1, 8)) WHERE ""SecretCode"" = '';");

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
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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
                column: "MedicalRecordId",
                unique: true,
                filter: "\"MedicalRecordId\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_PrescriptionId",
                table: "DocumentSignatures",
                column: "PrescriptionId",
                unique: true,
                filter: "\"PrescriptionId\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSignatures_Status",
                table: "DocumentSignatures",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentSignatures");

            migrationBuilder.DropIndex(
                name: "IX_Prescriptions_PublicId",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "SecretCode",
                table: "Prescriptions");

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

            migrationBuilder.CreateIndex(
                name: "IX_Prescriptions_DocumentHash",
                table: "Prescriptions",
                column: "DocumentHash",
                unique: true);
        }
    }
}
