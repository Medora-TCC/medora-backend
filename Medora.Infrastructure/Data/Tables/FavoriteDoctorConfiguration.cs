using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class FavoriteDoctorConfiguration : IEntityTypeConfiguration<FavoriteDoctor>
{
    public void Configure(EntityTypeBuilder<FavoriteDoctor> builder)
    {
        builder.ToTable("FavoriteDoctors");

        builder.HasKey(f => new { f.PatientId, f.DoctorId });

        builder.Property(f => f.CreatedAt)
            .IsRequired();

        builder.HasOne(f => f.Patient)
            .WithMany()
            .HasForeignKey(f => f.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Doctor)
            .WithMany()
            .HasForeignKey(f => f.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
