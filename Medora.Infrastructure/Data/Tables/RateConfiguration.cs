using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class RateConfiguration : IEntityTypeConfiguration<Rate>
{
    public void Configure(EntityTypeBuilder<Rate> builder)
    {
        builder.ToTable("Rates");

        builder.HasKey(r => r.Id);

        builder.ToTable("Rates", t => t.HasCheckConstraint(
    "CK_Rates_RatePoint", "\"RatePoint\" BETWEEN 1 AND 5"));

        builder.HasIndex(r => new { r.DoctorId, r.PatientId })
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");

        builder.Property(r => r.RatePoint)
            .HasColumnType("smallint")
            .IsRequired();

        builder.HasOne(r => r.Doctor)
            .WithMany()
            .HasForeignKey(r => r.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Patient)
            .WithMany()
            .HasForeignKey(r => r.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(r => r.DeletedAt == null);

    }
}
