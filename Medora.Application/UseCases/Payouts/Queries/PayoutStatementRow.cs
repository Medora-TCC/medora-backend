using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts.Queries;

/// <summary>
/// Raw data of a captured teleconsultation, used to derive its payout status.
/// </summary>
public record PayoutStatementRow
{
    public long AppointmentId { get; init; }
    public DateTime AppointmentStartDateTime { get; init; }
    public AppointmentStatus AppointmentStatus { get; init; }
    public decimal Amount { get; init; }
    public PaymentStatus PaymentStatus { get; init; }
    public DateTime? HeldAt { get; init; }
    public long? ClosingId { get; init; }
    public PayoutClosingStatus? ClosingStatus { get; init; }
    public long? DebitClosingId { get; init; }
}
