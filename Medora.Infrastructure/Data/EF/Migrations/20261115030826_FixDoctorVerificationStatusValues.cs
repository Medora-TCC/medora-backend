using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class FixDoctorVerificationStatusValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // o AlterColumn gerado pelo EF fica aqui em cima

            // corrige os médicos que já tinham recebido o valor padrão antigo
            migrationBuilder.Sql("""UPDATE "Doctors" SET "VerificationStatus" = 'None' WHERE "VerificationStatus" = 'none';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
