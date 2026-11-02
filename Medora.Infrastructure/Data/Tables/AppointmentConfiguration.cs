using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public const string UniqueActiveSlotIndex = "IX_Appointments_DoctorId_StartDateTime_Active";

    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");

        builder.HasKey(a => a.Id);

        builder.HasIndex(a => new { a.DoctorId, a.StartDateTime });

        builder.HasIndex(
                [nameof(Appointment.DoctorId), nameof(Appointment.StartDateTime)],
                UniqueActiveSlotIndex)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL AND \"Status\" <> 'Canceled'");

        builder.Property(a => a.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(a => a.Price)
            .IsRequired()
            .HasPrecision(10, 2)
            .HasDefaultValue(0m);

        builder.Property(a => a.StartDateTime)
            .IsRequired();

        builder.Property(a => a.EndDateTime)
            .IsRequired();

        builder.Property(a => a.TimeZoneId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(a => a.CancellationReason)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Doctor)
            .WithMany()
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
