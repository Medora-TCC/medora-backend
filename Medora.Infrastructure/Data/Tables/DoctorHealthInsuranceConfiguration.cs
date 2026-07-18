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
        builder.HasKey(dh => dh.Id);

        builder.HasIndex(dh => new { dh.DoctorId, dh.HealthInsuranceId });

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
            

    }
}
