using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class PayoutClosingItemConfiguration : IEntityTypeConfiguration<PayoutClosingItem>
{
    public const string UniquePaymentTypeIndex = "IX_PayoutClosingItems_PaymentId_Type";

    public void Configure(EntityTypeBuilder<PayoutClosingItem> builder)
    {
        builder.ToTable("PayoutClosingItems");

        builder.HasKey(i => i.Id);

        // Um pagamento é creditado no máximo uma vez e debitado no máximo uma vez.
        builder.HasIndex([nameof(PayoutClosingItem.PaymentId), nameof(PayoutClosingItem.Type)], UniquePaymentTypeIndex)
            .IsUnique();

        builder.Property(i => i.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(i => i.Amount)
            .IsRequired()
            .HasPrecision(10, 2);

        builder.Ignore(i => i.SignedAmount);

        builder.HasOne(i => i.Payment)
            .WithMany()
            .HasForeignKey(i => i.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
