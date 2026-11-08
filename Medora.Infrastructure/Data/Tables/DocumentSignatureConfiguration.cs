using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class DocumentSignatureConfiguration : IEntityTypeConfiguration<DocumentSignature>
{
    public void Configure(EntityTypeBuilder<DocumentSignature> builder)
    {
        builder.ToTable("DocumentSignatures", table =>
            table.HasCheckConstraint(
                "CK_DocumentSignatures_ExactlyOneDocument",
                @"(""MedicalRecordId"" IS NOT NULL AND ""PrescriptionId"" IS NULL)
                  OR (""MedicalRecordId"" IS NULL AND ""PrescriptionId"" IS NOT NULL)"));

        builder.HasKey(ds => ds.Id);

        builder.Property(ds => ds.Id)
            .UseIdentityColumn();

        builder.Property<uint>("xmin")
            .IsRowVersion()
            .HasColumnName("xmin");

        builder.Property(ds => ds.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(ds => ds.SignatureType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(ds => ds.BucketName)
            .IsRequired()
            .HasMaxLength(70);

        builder.Property(ds => ds.UnsignedObjectKey)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(ds => ds.UnsignedHash)
            .IsRequired()
            .HasColumnType("char(64)");

        builder.Property(ds => ds.SignedObjectKey)
            .HasMaxLength(255);

        builder.Property(ds => ds.SignedHash)
            .HasColumnType("char(64)");

        builder.Property(ds => ds.ExternalEnvelopeId)
            .HasMaxLength(100);

        builder.Property(ds => ds.IdempotencyKey)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(ds => ds.LastError)
            .HasColumnType("text");

        builder.Property(ds => ds.QueuedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(ds => ds.AssertedSignerAttributesJson)
            .HasColumnType("jsonb");

        builder.HasIndex(ds => ds.IdempotencyKey)
            .IsUnique();

        builder.HasIndex(ds => ds.ExternalEnvelopeId)
            .IsUnique()
            .HasFilter(@"""ExternalEnvelopeId"" IS NOT NULL");

        builder.HasIndex(ds => ds.Status);

        builder.HasIndex(ds => ds.MedicalRecordId)
            .IsUnique()
            .HasFilter(@"""MedicalRecordId"" IS NOT NULL AND ""DeletedAt"" IS NULL");

        builder.HasIndex(ds => ds.PrescriptionId)
            .IsUnique()
            .HasFilter(@"""PrescriptionId"" IS NOT NULL AND ""DeletedAt"" IS NULL");

        builder.HasOne(ds => ds.MedicalRecord)
            .WithMany()
            .HasForeignKey(ds => ds.MedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ds => ds.Prescription)
            .WithMany()
            .HasForeignKey(ds => ds.PrescriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(ds => ds.DeletedAt == null);
    }
}
