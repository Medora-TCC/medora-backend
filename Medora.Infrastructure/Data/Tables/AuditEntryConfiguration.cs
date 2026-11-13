using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Result)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.TraceId)
            .HasMaxLength(64);

        builder.Property(a => a.Role).
            HasMaxLength(30);

        builder.Property(a => a.IpAddress)
            .HasMaxLength(45);

        builder.Property(a => a.UserAgent)
            .HasMaxLength(512);

        builder.Property(a => a.HttpMethod)
            .HasMaxLength(10);

        builder.Property(a => a.Endpoint)
            .HasMaxLength(256);

        builder.Property(a => a.Process)
            .HasMaxLength(100);

        builder.Property(a => a.ResourceType)
            .HasMaxLength(100);

        builder.Property(a => a.ResourceId)
            .HasMaxLength(100);

        builder.Property(a => a.ErrorCode)
            .HasMaxLength(100);

        builder.Property(a => a.ExceptionType)
            .HasMaxLength(200);

        builder.Property(a => a.Message)
            .HasMaxLength(500);

        builder.Property(a => a.MetadataJson)
            .HasColumnType("jsonb");

        builder.HasIndex(a => a.OccurredAtUtc);

        builder.HasIndex(a => new { a.UserId, a.OccurredAtUtc });
        builder.HasIndex(a => new { a.Process, a.OccurredAtUtc });
        builder.HasIndex(a => new { a.ResourceType, a.ResourceId });
    }
}