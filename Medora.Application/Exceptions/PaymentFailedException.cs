namespace Medora.Application.Exceptions;

/// <summary>
/// Raised when the payment gateway does not authorize a payment (for example, a declined card).
/// </summary>
public class PaymentFailedException(string message) : Exception(message);
