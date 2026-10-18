using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class TeleAppointmentConfiguration : IEntityTypeConfiguration<TeleAppointment>
{
    public void Configure(EntityTypeBuilder<TeleAppointment> builder)
    {
        builder.HasKey(t => t.AppointmentId);

        builder.Property(t => t.MeetingUrl)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(t => t.MeetingCode)
            .IsUnique();

        builder.Property(t => t.Platform)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.MeetingCode)
            .IsRequired()
            .HasMaxLength(12)
            .HasColumnType("varchar(12)");

        builder.HasOne(t => t.PatientConsent)
            .WithOne()
            .HasForeignKey<TeleAppointment>(t => t.PatientConsentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Appointment)
            .WithOne()
            .HasForeignKey<TeleAppointment>(t => t.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
