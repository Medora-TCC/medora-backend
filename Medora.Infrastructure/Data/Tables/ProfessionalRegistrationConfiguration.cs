using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class ProfessionalRegistrationConfiguration : IEntityTypeConfiguration<ProfessionalRegistration>
{
    public void Configure(EntityTypeBuilder<ProfessionalRegistration> builder)
    {
        builder.ToTable("ProfessionalRegistrations");

        builder.HasKey(p => p.Id);

        builder.HasIndex(p => new { p.CouncilType, p.CouncilNumber, p.CouncilState })
            .IsUnique();

        builder.Property(p => p.CouncilType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(p => p.CouncilNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.CouncilState)
            .IsRequired()
            .HasColumnType("char(2)");

        builder.Property(p => p.CboCode)
            .IsRequired()
            .HasColumnType("char(6)");

        builder.HasQueryFilter(p => p.DeletedAt == null);

    }
}
