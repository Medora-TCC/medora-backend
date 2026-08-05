using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("People");

        builder.HasKey(x => x.Id);

        builder.HasIndex(p => p.CPF)
            .IsUnique();

        builder.Property(p => p.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.SocialName)
            .HasMaxLength(200);

        builder.Property(p => p.IsMotherUnknown)
            .IsRequired(false);

        builder.Property(p => p.MothersName)
            .HasMaxLength(200);

        builder.Property(p => p.BirthDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(p => p.Sex)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(p => p.Gender)
            .IsRequired(false)
            .HasMaxLength(150);

        builder.Property(p => p.Race)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(p => p.BirthCity)
            .HasMaxLength(150);

        builder.Property(p => p.BirthState)
            .IsRequired(false)
            .HasColumnType("char(2)");

        builder.Property(p => p.Phone)
            .IsRequired()
            .HasColumnType("char(13)");

        builder.Property(p => p.Phone2)
            .HasColumnType("char(13)");

        builder.Property(p => p.Nationality)
            .IsRequired()
            .HasMaxLength(230);

        builder.Property(p => p.CPF)
            .HasColumnType("char(11)");

        builder.Property(p => p.RG)
            .HasMaxLength(20);

        builder.Property(p => p.RGIssuer)
            .HasMaxLength(20);

        builder.Property(p => p.RGIssuerState)
            .HasColumnType("char(2)");

        builder.Property(p => p.RGIssueDate)
            .HasColumnType("date");

        builder.HasOne(p => p.User)
            .WithOne(u => u.Person)
            .HasForeignKey<Person>(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasQueryFilter(p => p.DeletedAt == null);

    }
}
