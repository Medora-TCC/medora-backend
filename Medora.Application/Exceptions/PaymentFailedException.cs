namespace Medora.Application.Exceptions;

/// <summary>
/// Raised when the payment gateway refuses an operation (a declined card, a failed capture, cancellation or refund).
/// </summary>
/// <param name="message">What failed, written for the user who triggered the operation.</param>
/// <param name="gatewayReason">The reason returned by the gateway, when there is one.</param>
public class PaymentFailedException(string message, string? gatewayReason = null) : Exception(message)
{
    public const string Declined = "O pagamento não foi autorizado. Confira os dados do cartão ou tente outro cartão.";
    public const string CaptureFailed = "Não foi possível cobrar o paciente agora. Tente de novo em alguns minutos.";
    public const string ReleaseFailed = "Não foi possível liberar o valor reservado no cartão agora. Tente de novo em alguns minutos.";
    public const string RefundFailed = "Não foi possível estornar o pagamento agora. Tente de novo em alguns minutos.";

    /// <summary>
    /// Gets the reason returned by the gateway, kept apart from the message shown to the user.
    /// </summary>
    public string? GatewayReason { get; } = gatewayReason;
}
