using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts.Dtos;

/// <summary>
/// A captured teleconsultation that needs the administrator: already past and not completed by the
/// doctor, or with the payout held.
/// </summary>
public record PayoutAttentionItem
{
    public long AppointmentId { get; init; }
    public long PaymentId { get; init; }
    public Guid DoctorId { get; init; }
    public string DoctorName { get; init; } = string.Empty;
    public DateTime AppointmentStartDateTime { get; init; }
    public AppointmentStatus AppointmentStatus { get; init; }
    public decimal Amount { get; init; }
    public string? HoldReason { get; init; }
    public DateTime? HeldAt { get; init; }

    /// <summary>
    /// Gets the open patient report of the appointment, when there is one.
    /// </summary>
    public long? IssueId { get; init; }
    public AppointmentIssueReason? IssueReason { get; init; }
}
