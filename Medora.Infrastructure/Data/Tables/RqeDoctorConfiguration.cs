using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class RqeDoctorConfiguration : IEntityTypeConfiguration<RqeDoctor>
{
    public void Configure(EntityTypeBuilder<RqeDoctor> builder)
    {
        builder.ToTable("RqeDoctors");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .UseIdentityColumn();

        builder.HasIndex(r => new { r.DoctorId, r.SpecialtyId })
            .IsUnique();

        builder.Property(r => r.RqeCode)
            .IsRequired()
            .HasMaxLength(15);

        builder.Property(r => r.Priority);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_RqeDoctors_Priority", "\"Priority\" BETWEEN 1 AND 3"));

        builder.HasIndex(r => new { r.DoctorId, r.Priority })
            .IsUnique()
            .HasFilter("\"Priority\" IS NOT NULL");

        builder.HasOne(r => r.Doctor)
            .WithMany(d => d.RqeDoctors)
            .HasForeignKey(r => r.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Specialty)
            .WithMany()
            .HasForeignKey(r => r.SpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(r => r.DeletedAt == null);
    }
}
