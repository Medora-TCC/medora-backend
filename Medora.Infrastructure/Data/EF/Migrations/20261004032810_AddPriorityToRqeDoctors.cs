using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddPriorityToRqeDoctors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<short>(
                name: "Priority",
                table: "RqeDoctors",
                type: "smallint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RqeDoctors_DoctorId_Priority",
                table: "RqeDoctors",
                columns: new[] { "DoctorId", "Priority" },
                unique: true,
                filter: "\"Priority\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RqeDoctors_Priority",
                table: "RqeDoctors",
                sql: "\"Priority\" BETWEEN 1 AND 3");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RqeDoctors_DoctorId_Priority",
                table: "RqeDoctors");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RqeDoctors_Priority",
                table: "RqeDoctors");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "RqeDoctors");
        }
    }
}
