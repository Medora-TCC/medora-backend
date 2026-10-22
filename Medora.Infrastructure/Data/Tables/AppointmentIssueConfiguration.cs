using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class AppointmentIssueConfiguration : IEntityTypeConfiguration<AppointmentIssue>
{
    public void Configure(EntityTypeBuilder<AppointmentIssue> builder)
    {
        builder.ToTable("AppointmentIssues");

        builder.HasKey(i => i.Id);

        // Um relato por consulta.
        builder.HasIndex(i => i.AppointmentId)
            .IsUnique();

        builder.HasIndex(i => i.Status);

        builder.Property(i => i.Reason)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(i => i.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(i => i.Resolution)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasOne(i => i.Appointment)
            .WithMany()
            .HasForeignKey(i => i.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Patient>()
            .WithMany()
            .HasForeignKey(i => i.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
