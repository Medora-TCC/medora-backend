using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

/// <summary>
/// Monthly payout of a doctor: the completed teleconsultations credited in the month, minus the
/// refunds of teleconsultations already credited before. Financial record, so it has no soft delete.
/// </summary>
public class PayoutClosing : IAuditable
{
    private readonly List<PayoutClosingItem> _items = [];

    private PayoutClosing()
    {
    }

    public long Id { get; private set; }

    public Guid DoctorId { get; private set; }

    public Doctor Doctor { get; private set; } = null!;

    /// <summary>
    /// Gets the first day of the month this closing refers to.
    /// </summary>
    public DateOnly ReferenceMonth { get; private set; }

    public PayoutClosingStatus Status { get; private set; }

    /// <summary>
    /// Gets the amount to pay the doctor: credits minus debits.
    /// </summary>
    public decimal TotalAmount { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    public Guid? ApprovedByUserId { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    public Guid? PaidByUserId { get; private set; }

    /// <summary>
    /// Gets the reference of the transfer made to the doctor, such as the Pix end-to-end id.
    /// </summary>
    public string? PaymentReference { get; private set; }

    public IReadOnlyCollection<PayoutClosingItem> Items => _items;

    /// <summary>
    /// Creates a closing awaiting approval.
    /// </summary>
    /// <param name="doctorId">The doctor being paid.</param>
    /// <param name="referenceMonth">Any day of the reference month.</param>
    /// <param name="items">The credits and debits of the closing.</param>
    public static PayoutClosing Create(Guid doctorId, DateOnly referenceMonth, IEnumerable<PayoutClosingItem> items)
    {
        var closing = new PayoutClosing
        {
            DoctorId = doctorId,
            ReferenceMonth = new DateOnly(referenceMonth.Year, referenceMonth.Month, 1),
            Status = PayoutClosingStatus.PendingApproval
        };

        closing._items.AddRange(items);

        if (closing._items.Count == 0)
            throw new ArgumentException("A closing needs at least one item.", nameof(items));

        closing.TotalAmount = closing._items.Sum(item => item.SignedAmount);

        if (closing.TotalAmount <= 0)
            throw new InvalidOperationException("A closing total must be greater than zero.");

        return closing;
    }

    /// <summary>
    /// Approves the closing after the administrator review.
    /// </summary>
    /// <param name="userId">The administrator's user identifier.</param>
    public void Approve(Guid userId)
    {
        if (Status != PayoutClosingStatus.PendingApproval)
            throw new InvalidOperationException("Only a closing pending approval can be approved.");

        Status = PayoutClosingStatus.Approved;
        ApprovedAt = DateTimeOffset.UtcNow;
        ApprovedByUserId = userId;
    }

    /// <summary>
    /// Records that the doctor was paid.
    /// </summary>
    /// <param name="userId">The administrator's user identifier.</param>
    /// <param name="paidAt">When the transfer was made.</param>
    /// <param name="paymentReference">The transfer reference, such as the Pix end-to-end id.</param>
    public void MarkAsPaid(Guid userId, DateTimeOffset paidAt, string paymentReference)
    {
        if (Status != PayoutClosingStatus.Approved)
            throw new InvalidOperationException("Only an approved closing can be marked as paid.");

        if (string.IsNullOrWhiteSpace(paymentReference))
            throw new ArgumentException("Payment reference is required.", nameof(paymentReference));

        Status = PayoutClosingStatus.Paid;
        PaidAt = paidAt.ToUniversalTime();
        PaidByUserId = userId;
        PaymentReference = paymentReference.Trim();
    }

    /// <summary>
    /// Gets whether the closing can still be discarded, which is only before the payment.
    /// </summary>
    public bool CanBeDiscarded => Status != PayoutClosingStatus.Paid;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
