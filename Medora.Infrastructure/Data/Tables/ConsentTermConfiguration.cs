using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class ConsentTermConfiguration : IEntityTypeConfiguration<ConsentTerm>
{
    public void Configure(EntityTypeBuilder<ConsentTerm> builder)
    {
        builder.ToTable("ConsentTerms");

        builder.HasIndex(ct => new { ct.Type, ct.Version }).IsUnique();

        builder.HasKey(ct => ct.Id);
        
        builder.Property(ct => ct.Title)
            .IsRequired()
            .HasMaxLength(200);
        
        builder.Property(ct => ct.Content)
            .IsRequired();
        
        builder.Property(ct => ct.Version)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(ct => ct.Type)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasQueryFilter(ct => ct.DeletedAt == null);
    }
}
