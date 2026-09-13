using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class UserRecoveryCodeConfiguration : IEntityTypeConfiguration<UserBackupCodes>
{
    public void Configure(EntityTypeBuilder<UserBackupCodes> builder)
    {
        builder.ToTable("UserRecoveryCodes");

        builder.HasKey(urc => new { urc.UserId, urc.Code });

        builder.Property(urc => urc.Code)
            .IsRequired();

        builder.Property(urc => urc.UserId)
            .IsRequired();

        builder.HasOne(u => u.User)
            .WithOne()
            .HasForeignKey<UserBackupCodes>(urc => urc.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
