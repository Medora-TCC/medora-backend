using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts.Dtos;

/// <summary>
/// A line of a closing. Carries no patient data on purpose (LGPD: minimum necessary).
/// </summary>
public record PayoutClosingItemDetail
{
    public long PaymentId { get; init; }
    public long AppointmentId { get; init; }
    public DateTime AppointmentStartDateTime { get; init; }
    public PayoutItemType Type { get; init; }
    public decimal Amount { get; init; }
}
