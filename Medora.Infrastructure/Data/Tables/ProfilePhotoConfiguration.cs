using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class ProfilePhotoConfiguration : IEntityTypeConfiguration<ProfilePhoto>
{
    public void Configure(EntityTypeBuilder<ProfilePhoto> builder)
    {
        builder.ToTable("ProfilePhotos");

        builder.HasKey(p => p.UserId);

        builder.Property(p => p.Key)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.BucketName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.ContentType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.SizeBytes)
            .IsRequired();

        builder.HasOne(p => p.User)
            .WithOne()
            .HasForeignKey<ProfilePhoto>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
