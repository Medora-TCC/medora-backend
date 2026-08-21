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

        builder.HasKey(dc => dc.Id);

        builder.Property(dc => dc.Id)
            .UseIdentityColumn();

        builder.Property(dc => dc.SizeBytes)
            .IsRequired();

        builder.Property(dc => dc.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(60);

        builder.Property(dc => dc.Key)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(dc => dc.BucketName)
            .IsRequired()
            .HasMaxLength(70);

        builder.Property(dc => dc.OriginalName)
            .IsRequired()
            .HasMaxLength(255);

        builder.HasOne(dc => dc.Doctor)
            .WithMany()
            .HasForeignKey(dc => dc.Doctor.Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dc => dc.Patient)
            .WithMany()
            .HasForeignKey(dc => dc.Patient)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
