using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("Addresses");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .UseIdentityColumn();

        builder.Property(a => a.Street)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.Number)
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(a => a.State)
            .HasColumnType("char(2)")
            .IsRequired();

        builder.Property(a => a.City)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.Neighborhood)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.PostalCode)
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(a => a.Complement)
            .HasMaxLength(100);

        builder.HasOne(a => a.Doctor)
            .WithOne()
            .HasForeignKey<Address>(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(a => a.DeletedAt == null);

    }
}
