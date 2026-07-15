using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class ForeignerConfiguration : IEntityTypeConfiguration<Foreigner>
{
    public void Configure(EntityTypeBuilder<Foreigner> builder)
    {
        builder.ToTable("Foreigners");

        builder.HasKey(b => b.PersonId);

        builder.Property(b => b.BirthCountry)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.NaturalizationDate);

        builder.Property(b => b.PassportNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(b => b.PassportIssuerCountry)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.PassportIssueDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(b => b.PassportExpirationDate)
            .IsRequired()
            .HasColumnType("date");

        builder.HasOne(b => b.Person)
            .WithOne(p => p.Foreigner)
            .HasForeignKey<Foreigner>(b => b.PersonId);

    }
}
