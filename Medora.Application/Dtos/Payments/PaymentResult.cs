using Medora.Domain.Enums;

namespace Medora.Application.DTOs.Payments;

public sealed record PaymentResult(
    bool Success,
    string? GatewayPaymentId,
    PaymentStatus Status,
    string? ErrorMessage = null,
    string? CardBrand = null,
    string? CardLastFour = null);
