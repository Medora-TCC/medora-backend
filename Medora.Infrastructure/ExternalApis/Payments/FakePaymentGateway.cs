using Medora.Application.DTOs.Payments;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;

namespace Medora.Infrastructure.ExternalApis.Payments;

/// <summary>
/// In-memory fake payment gateway used for development and testing.
/// </summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly Dictionary<string, FakePayment> _payments = new();
    private readonly object _syncRoot = new();
    private readonly string _scenario;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakePaymentGateway"/> class.
    /// </summary>
    /// <param name="scenario">The scenario to simulate: success, failure or pending.</param>
    public FakePaymentGateway(string scenario)
    {
        _scenario = scenario.Trim().ToLowerInvariant();

        if (_scenario is not ("success" or "failure" or "pending"))
        {
            throw new ArgumentException(
                "The scenario must be 'success', 'failure' or 'pending'.",
                nameof(scenario));
        }
    }

    /// <inheritdoc />
    public Task<PaymentResult> AuthorizeAsync(
        long appointmentId,
        decimal amount,
        string token,
        int installments,
        string paymentMethodId,
        string payerEmail)
    {
        if (amount <= 0)
            return Task.FromResult(Failure(PaymentStatus.Failed, "The payment amount must be greater than zero."));

        if (installments <= 0)
            return Task.FromResult(Failure(PaymentStatus.Failed, "The number of installments must be greater than zero."));

        if (_scenario == "failure" || token.Contains("fail", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(Failure(PaymentStatus.Failed, "The payment was declined by the fake gateway."));

        var gatewayPaymentId = $"fake_{Guid.NewGuid():N}";
        var status = _scenario == "pending" || token.Contains("pending", StringComparison.OrdinalIgnoreCase)
            ? PaymentStatus.Pending
            : PaymentStatus.Authorized;
        var payment = new FakePayment(appointmentId, amount, installments, status);

        lock (_syncRoot)
            _payments[gatewayPaymentId] = payment;

        return Task.FromResult(ToResult(gatewayPaymentId, payment));
    }

    /// <inheritdoc />
    public Task<PaymentResult> CaptureAsync(string gatewayPaymentId)
    {
        lock (_syncRoot)
        {
            if (!_payments.TryGetValue(gatewayPaymentId, out var payment))
                return Task.FromResult(NotFound());

            if (payment.Status != PaymentStatus.Authorized)
                return Task.FromResult(Failure(payment.Status, $"Payment cannot be captured from status '{payment.Status}'.", gatewayPaymentId));

            payment.Status = PaymentStatus.Captured;
            return Task.FromResult(ToResult(gatewayPaymentId, payment));
        }
    }

    /// <inheritdoc />
    public Task<PaymentResult> CancelAuthorizationAsync(string gatewayPaymentId)
    {
        lock (_syncRoot)
        {
            if (!_payments.TryGetValue(gatewayPaymentId, out var payment))
                return Task.FromResult(NotFound());

            if (payment.Status != PaymentStatus.Authorized)
                return Task.FromResult(Failure(payment.Status, $"Payment authorization cannot be cancelled from status '{payment.Status}'.", gatewayPaymentId));

            payment.Status = PaymentStatus.Cancelled;
            return Task.FromResult(ToResult(gatewayPaymentId, payment));
        }
    }

    /// <inheritdoc />
    public Task<PaymentResult> RefundAsync(string gatewayPaymentId, string? reason = null)
    {
        lock (_syncRoot)
        {
            if (!_payments.TryGetValue(gatewayPaymentId, out var payment))
                return Task.FromResult(NotFound());

            if (payment.Status != PaymentStatus.Captured)
                return Task.FromResult(Failure(payment.Status, $"Payment cannot be refunded from status '{payment.Status}'.", gatewayPaymentId));

            payment.Status = PaymentStatus.Refunded;
            payment.RefundReason = reason;
            return Task.FromResult(ToResult(gatewayPaymentId, payment));
        }
    }

    /// <inheritdoc />
    public Task<PaymentResult> GetStatusAsync(string gatewayPaymentId)
    {
        lock (_syncRoot)
        {
            return !_payments.TryGetValue(gatewayPaymentId, out var payment)
                ? Task.FromResult(NotFound())
                : Task.FromResult(ToResult(gatewayPaymentId, payment));
        }
    }

    private static PaymentResult ToResult(string gatewayPaymentId, FakePayment payment) => new(
        payment.Status != PaymentStatus.Failed,
        gatewayPaymentId,
        payment.Status,
        CardBrand: "fake",
        CardLastFour: "0000");

    private static PaymentResult Failure(PaymentStatus status, string message, string? gatewayPaymentId = null) => new(
        false,
        gatewayPaymentId,
        status,
        ErrorMessage: message);

    private static PaymentResult NotFound() => Failure(PaymentStatus.Failed, "The payment was not found.");

    private sealed class FakePayment(long appointmentId, decimal amount, int installments, PaymentStatus status)
    {
        public long AppointmentId { get; } = appointmentId;
        public decimal Amount { get; } = amount;
        public int Installments { get; } = installments;
        public PaymentStatus Status { get; set; } = status;
        public string? RefundReason { get; set; }
    }
}
