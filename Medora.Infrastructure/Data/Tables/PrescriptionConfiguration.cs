using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .UseIdentityColumn();

        builder.HasIndex(p => p.PatientId);

        builder.HasIndex(p => p.PublicId)
            .IsUnique();

        builder.Property(p => p.PublicId)
            .IsRequired();

        builder.Property(p => p.ContentText)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(p => p.SecretCode)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(p => p.ValidForDays)
            .IsRequired();

        builder.HasOne(p => p.MedicalRecord)
            .WithMany()
            .HasForeignKey(p => p.MedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Patient)
            .WithMany()
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Doctor)
            .WithMany()
            .HasForeignKey(p => p.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
