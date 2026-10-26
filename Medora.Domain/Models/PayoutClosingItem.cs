using Medora.Domain.Enums;

namespace Medora.Domain.Models;

/// <summary>
/// A payment inside a closing: a credit for a completed teleconsultation or a debit for a refund
/// of a teleconsultation credited before. Holds only identifiers and amounts, no patient data.
/// </summary>
public class PayoutClosingItem
{
    private PayoutClosingItem()
    {
    }

    public long Id { get; private set; }

    public long PayoutClosingId { get; private set; }

    public PayoutClosing PayoutClosing { get; private set; } = null!;

    public long PaymentId { get; private set; }

    public Payment Payment { get; private set; } = null!;

    public PayoutItemType Type { get; private set; }

    /// <summary>
    /// Gets the amount, always positive. The type tells whether it adds or subtracts.
    /// </summary>
    public decimal Amount { get; private set; }

    /// <summary>
    /// Gets the amount with its sign: positive for a credit, negative for a debit.
    /// </summary>
    public decimal SignedAmount => Type == PayoutItemType.Credit ? Amount : -Amount;

    /// <summary>
    /// Creates a credit for a completed teleconsultation.
    /// </summary>
    public static PayoutClosingItem Credit(long paymentId, decimal amount) => Create(paymentId, PayoutItemType.Credit, amount);

    /// <summary>
    /// Creates a debit for a refund of a teleconsultation already credited.
    /// </summary>
    public static PayoutClosingItem Debit(long paymentId, decimal amount) => Create(paymentId, PayoutItemType.Debit, amount);

    private static PayoutClosingItem Create(long paymentId, PayoutItemType type, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.", nameof(amount));

        return new PayoutClosingItem
        {
            PaymentId = paymentId,
            Type = type,
            Amount = amount
        };
    }
}
