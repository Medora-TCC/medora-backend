using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class DoctorEducationConfiguration : IEntityTypeConfiguration<DoctorEducation>
{
    public void Configure(EntityTypeBuilder<DoctorEducation> builder)
    {
        builder.ToTable("DoctorEducations");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Type)
            .HasConversion<string>()
            .HasMaxLength(30);
        builder.Property(e => e.Institution)
            .IsRequired()
            .HasMaxLength(200);
        builder.Property(e => e.Course)
            .IsRequired()
            .HasMaxLength(200);

        builder.HasOne(e => e.Doctor)
            .WithMany(d => d.Educations)
            .HasForeignKey(e => e.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.DoctorId);
        builder.HasQueryFilter(e => e.DeletedAt == null);
    }
}