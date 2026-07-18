using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class MedicalRecordConfiguration : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("MedicalRecords");

        builder.HasKey(mr => mr.Id);

        builder.HasIndex(mr => mr.PatientId);

        builder.Property(mr => mr.ContentJson)
               .IsRequired()
               .HasColumnType("jsonb");

        builder.HasOne(mr => mr.Doctor)
               .WithMany()
               .HasForeignKey(mr => mr.DoctorId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(mr => mr.Patient)
               .WithMany()
               .HasForeignKey(mr => mr.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(mr => mr.Appointment)
            .WithOne()
            .HasForeignKey<MedicalRecord>(mr => mr.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(mr => mr.DeletedAt == null);
    }
}
