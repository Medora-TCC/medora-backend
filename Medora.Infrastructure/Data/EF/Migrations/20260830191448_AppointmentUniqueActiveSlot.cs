using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AppointmentUniqueActiveSlot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorId_StartDateTime_Active",
                table: "Appointments",
                columns: new[] { "DoctorId", "StartDateTime" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL AND \"Status\" <> 'Canceled'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_DoctorId_StartDateTime_Active",
                table: "Appointments");
        }
    }
}
