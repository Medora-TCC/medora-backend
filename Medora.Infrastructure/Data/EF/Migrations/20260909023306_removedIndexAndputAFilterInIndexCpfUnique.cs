using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class removedIndexAndputAFilterInIndexCpfUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_People_CPF_Nationality",
                table: "People");

            migrationBuilder.CreateIndex(
                name: "IX_People_CPF",
                table: "People",
                column: "CPF",
                unique: true,
                filter: "\"CPF\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_People_CPF",
                table: "People");

            migrationBuilder.CreateIndex(
                name: "IX_People_CPF_Nationality",
                table: "People",
                columns: new[] { "CPF", "Nationality" },
                unique: true);
        }
    }
}
