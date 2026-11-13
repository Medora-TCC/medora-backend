using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts.Dtos;

/// <summary>
/// A teleconsultation in the doctor's statement ("Meus ganhos").
/// </summary>
public record PayoutStatementLine
{
    public long AppointmentId { get; init; }
    public DateTime AppointmentStartDateTime { get; init; }
    public AppointmentStatus AppointmentStatus { get; init; }
    public decimal Amount { get; init; }
    public PayoutLineStatus Status { get; init; }
    public long? ClosingId { get; init; }

    /// <summary>
    /// Gets whether the teleconsultation was refunded after entering a closing,
    /// which becomes a debit in the next closing.
    /// </summary>
    public bool RefundedAfterCredit { get; init; }

    public long? DebitClosingId { get; init; }
}
