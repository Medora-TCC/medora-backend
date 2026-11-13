using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class BackfillDoctorVerificationDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Todo médico cadastrado teve o CRM confirmado no conselho no dia do cadastro,
            // mas essa data não era gravada. Sem ela o médico sumiria da busca.
            migrationBuilder.Sql("""
                UPDATE "Doctors"
                SET "VerificationDate" = "CreatedAt"
                WHERE "VerificationDate" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sem volta: depois do backfill não há como saber quais datas eram nulas.
        }
    }
}
