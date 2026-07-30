using System;
using System.Collections.Generic;
using System.Text;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Medora.Infrastructure.Data.Tables;

internal class DoctorHealthInsuranceConfiguration : IEntityTypeConfiguration<DoctorHealthInsurance>
{
    public void Configure(EntityTypeBuilder<DoctorHealthInsurance> builder)
    {
        builder.ToTable("DoctorHealthInsurances");
        
        builder.HasKey(dh => dh.Id);

        builder.Property(dh => dh.Id)
            .UseIdentityColumn();

        builder.HasIndex(dh => new { dh.DoctorId, dh.HealthInsuranceId })
            .IsUnique();

        builder.Property(dh => dh.ProviderCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(dh => dh.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasOne(dh => dh.Doctor)
            .WithMany()
            .HasForeignKey(dh => dh.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dh => dh.HealthInsurance)
            .WithMany()
            .HasForeignKey(dh => dh.HealthInsuranceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(dh => dh.DeletedAt == null);

    }
}
