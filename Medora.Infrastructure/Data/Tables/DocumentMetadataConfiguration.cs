using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class DocumentMetadataConfiguration : IEntityTypeConfiguration<DocumentMetadata>
{
    public void Configure(EntityTypeBuilder<DocumentMetadata> builder)
    {
        builder.ToTable("DocumentCategories");

        builder.HasKey(dm => dm.Id);

        builder.Property(dm => dm.Id)
            .UseIdentityColumn();

        builder.Property(dm => dm.SizeBytes)
            .IsRequired();

        builder.Property(dm => dm.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(60);

        builder.Property(dm => dm.Key)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(dm => dm.BucketName)
            .IsRequired()
            .HasMaxLength(70);

        builder.Property(dm => dm.OriginalName)
            .IsRequired()
            .HasMaxLength(255);

        builder.HasOne(dm => dm.Doctor)
            .WithMany()
            .HasForeignKey(dm => dm.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dm => dm.Patient)
            .WithMany()
            .HasForeignKey(dm => dm.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
