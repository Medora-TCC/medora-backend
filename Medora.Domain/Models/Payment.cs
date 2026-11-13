using System;
using System.Collections.Generic;
using System.Text;

using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

public class Payment : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public long AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    public PaymentMethod Method { get; private set; }

    public RefundReason? RefundReason { get; private set; }

    public string? FailureReason { get; private set; }

    public string? GatewayPaymentId { get; private set; }

    public string IdempotencyKey { get; private set; } = null!;

    public DateTimeOffset? AuthorizedAt { get; private set; }

    public DateTimeOffset? CapturedAt { get; private set; }

    public DateTimeOffset? RefundedAt { get; private set; }

    public string? CardBrand { get; private set; }

    public string? CardLastFour { get; private set; }

    public int Installments { get; private set; } = 1;

    public void SetPaymentDetails(decimal amount, PaymentMethod method)
    {
        if (IdempotencyKey is not null)
            throw new InvalidOperationException("Payment details cannot be redefined.");

        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.");

        Amount = amount;
        Method = method;
        Status = PaymentStatus.Pending;
        IdempotencyKey = Guid.NewGuid().ToString("N");
    }

    public static Payment CreateAuthorized(
        long appointmentId,
        decimal amount,
        string? gatewayPaymentId,
        string? cardBrand,
        string? cardLastFour,
        int installments = 1)
    {
        var payment = new Payment
        {
            AppointmentId = appointmentId,
            GatewayPaymentId = gatewayPaymentId,
            CardBrand = cardBrand,
            CardLastFour = cardLastFour,
            Installments = installments,
            AuthorizedAt = DateTimeOffset.UtcNow
        };

        payment.SetPaymentDetails(amount, PaymentMethod.CreditCard);
        payment.Status = PaymentStatus.Authorized;

        return payment;
    }

    public void Capture()
    {
        Status = PaymentStatus.Captured;
        CapturedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        Status = PaymentStatus.Cancelled;
    }

    public void Refund(RefundReason reason)
    {
        Status = PaymentStatus.Refunded;
        RefundedAt = DateTimeOffset.UtcNow;
        RefundReason = reason;
    }

    /// <summary>
    /// Gets why the payout of this payment is held (by an administrator or by a patient report). Null when it is not held.
    /// </summary>
    public string? HoldReason { get; private set; }

    /// <summary>
    /// Gets when the payout was held.
    /// </summary>
    public DateTimeOffset? HeldAt { get; private set; }

    /// <summary>
    /// Gets the user identifier of who held the payout: the administrator or the reporting patient.
    /// </summary>
    public Guid? HeldByUserId { get; private set; }

    /// <summary>
    /// Gets whether the payout of this payment is held and stays out of the closings.
    /// </summary>
    public bool IsHeld => HeldAt is not null;

    /// <summary>
    /// Holds the payout of a captured payment until an administrator releases it or refunds the patient.
    /// </summary>
    /// <param name="reason">Why the payout is held.</param>
    /// <param name="userId">The identifier of the user holding it.</param>
    public void Hold(string reason, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Hold reason is required.", nameof(reason));

        if (Status != PaymentStatus.Captured)
            throw new InvalidOperationException("Only a captured payment can be held.");

        HoldReason = reason.Trim();
        HeldAt = DateTimeOffset.UtcNow;
        HeldByUserId = userId;
    }

    /// <summary>
    /// Releases a held payout, so it can enter the next closing.
    /// </summary>
    public void ReleaseHold()
    {
        HoldReason = null;
        HeldAt = null;
        HeldByUserId = null;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
