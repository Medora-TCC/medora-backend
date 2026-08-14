using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class UserRecoveryCodeConfiguration : IEntityTypeConfiguration<UserRecoveryCode>
{
    public void Configure(EntityTypeBuilder<UserRecoveryCode> builder)
    {
        builder.ToTable("UserRecoveryCodes");

        builder.HasKey(urc => new { urc.UserId, urc.Code });

        builder.Property(urc => urc.Code)
            .IsRequired();

        builder.Property(urc => urc.UserId)
            .IsRequired();

        builder.HasOne(u => u.User)
            .WithOne()
            .HasForeignKey<UserRecoveryCode>(urc => urc.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
