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

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
