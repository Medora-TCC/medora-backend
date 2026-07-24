using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");

        builder.HasKey(x => x.Id);

        builder.Property(d => d.Id)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasOne(x => x.Person)
               .WithOne(x => x.Doctor)
               .HasForeignKey<Doctor>(x => x.PersonId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.ProfessionalRegistration)
            .WithOne(pr => pr.Doctor)
            .HasForeignKey(pr => pr.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(d => d.DeletedAt == null);
    }
}
