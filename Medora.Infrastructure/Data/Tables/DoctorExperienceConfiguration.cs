using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class DoctorExperienceConfiguration : IEntityTypeConfiguration<DoctorExperience>
{
    public void Configure(EntityTypeBuilder<DoctorExperience> builder)
    {
        builder.ToTable("DoctorExperiences");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Position)
            .IsRequired()
            .HasMaxLength(150);
        builder.Property(e => e.Organization)
            .IsRequired()
            .HasMaxLength(200);
        builder.Property(e => e.Location)
            .HasMaxLength(150);
        builder.Property(e => e.Description)
            .HasMaxLength(1000);

        builder.HasOne(e => e.Doctor)
            .WithMany(d => d.Experiences)
            .HasForeignKey(e => e.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.DoctorId);
        builder.HasQueryFilter(e => e.DeletedAt == null);
    }
}