using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class LegalGuardianConfiguration : IEntityTypeConfiguration<LegalGuardian>
{
    public void Configure(EntityTypeBuilder<LegalGuardian> builder)
    {
        builder.ToTable("LegalGuardians");

        builder.HasKey(lg => lg.Id);

        builder.Property(lg => lg.Id)
               .UseIdentityColumn();

        builder.Property(lg => lg.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(lg => lg.CPF)
            .IsRequired()
            .HasColumnType("char(11)");

        builder.Property(lg => lg.RelationShipType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasOne(lg => lg.Patient)
            .WithMany()
            .HasForeignKey(lg => lg.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(lg => lg.DeletedAt == null);
    }
}
