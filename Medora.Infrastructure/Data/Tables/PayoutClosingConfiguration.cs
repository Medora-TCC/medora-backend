using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class PayoutClosingConfiguration : IEntityTypeConfiguration<PayoutClosing>
{
    public const string UniqueDoctorMonthIndex = "IX_PayoutClosings_DoctorId_ReferenceMonth";

    public void Configure(EntityTypeBuilder<PayoutClosing> builder)
    {
        builder.ToTable("PayoutClosings");

        builder.HasKey(c => c.Id);

        // Um fechamento por médico por mês.
        builder.HasIndex([nameof(PayoutClosing.DoctorId), nameof(PayoutClosing.ReferenceMonth)], UniqueDoctorMonthIndex)
            .IsUnique();

        builder.Property(c => c.ReferenceMonth)
            .IsRequired();

        builder.Property(c => c.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(c => c.TotalAmount)
            .IsRequired()
            .HasPrecision(10, 2);

        builder.Property(c => c.PaymentReference)
            .HasMaxLength(100);

        builder.HasOne(c => c.Doctor)
            .WithMany()
            .HasForeignKey(c => c.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Items)
            .WithOne(i => i.PayoutClosing)
            .HasForeignKey(i => i.PayoutClosingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
