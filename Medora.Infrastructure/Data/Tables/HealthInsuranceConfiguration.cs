using System;
using System.Collections.Generic;
using System.Text;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Medora.Infrastructure.Data.Tables;

internal class HealthInsuranceConfiguration : IEntityTypeConfiguration<HealthInsurance>
{
    public void Configure(EntityTypeBuilder<HealthInsurance> builder)
    {
        builder.ToTable("HealthInsurances");

        builder.HasKey(h => h.Id);

        builder.HasIndex(h => h.AnsCode)
            .IsUnique();
        
        builder.HasIndex(h => h.AnsCode)
            .IsUnique();

        builder.Property(h => h.AnsCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(h => h.PlanCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(h => h.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(h => h.Abbreviation)
            .HasMaxLength(30);

        builder.HasQueryFilter(h => h.DeletedAt == null);

    }
}
