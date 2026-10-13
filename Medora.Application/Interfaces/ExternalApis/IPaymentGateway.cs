using Medora.Application.DTOs.Payments;

namespace Medora.Application.Interfaces.ExternalApis;

/// <summary>
/// Defines operations for authorizing, capturing, cancelling and refunding payments.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>
    /// Reserves the specified amount for an appointment.
    /// </summary>
    /// <param name="appointmentId">The appointment identifier.</param>
    /// <param name="amount">The amount to authorize.</param>
    /// <param name="token">The payment token.</param>
    /// <param name="installments">The number of installments.</param>
    /// <param name="paymentMethodId">The card brand identifier (for example, visa or master).</param>
    /// <param name="payerEmail">The payer e-mail address.</param>
    /// <returns>The authorization result.</returns>
    Task<PaymentResult> AuthorizeAsync(
        long appointmentId,
        decimal amount,
        string token,
        int installments,
        string paymentMethodId,
        string payerEmail);

    /// <summary>
    /// Captures an authorized payment.
    /// </summary>
    /// <param name="gatewayPaymentId">The payment identifier returned by the gateway.</param>
    /// <returns>The capture result.</returns>
    Task<PaymentResult> CaptureAsync(string gatewayPaymentId);

    /// <summary>
    /// Cancels an authorization and releases the reserved amount.
    /// </summary>
    /// <param name="gatewayPaymentId">The payment identifier returned by the gateway.</param>
    /// <returns>The cancellation result.</returns>
    Task<PaymentResult> CancelAuthorizationAsync(string gatewayPaymentId);

    /// <summary>
    /// Refunds a captured payment.
    /// </summary>
    /// <param name="gatewayPaymentId">The payment identifier returned by the gateway.</param>
    /// <param name="reason">The optional refund reason.</param>
    /// <returns>The refund result.</returns>
    Task<PaymentResult> RefundAsync(string gatewayPaymentId, string? reason = null);

    /// <summary>
    /// Gets the current payment status.
    /// </summary>
    /// <param name="gatewayPaymentId">The payment identifier returned by the gateway.</param>
    /// <returns>The current payment status result.</returns>
    Task<PaymentResult> GetStatusAsync(string gatewayPaymentId);
}
