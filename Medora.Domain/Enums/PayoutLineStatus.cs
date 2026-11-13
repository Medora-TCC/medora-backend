namespace Medora.Domain.Enums;

/// <summary>
/// Payout state of a captured teleconsultation, derived from the payment, the appointment and the closings.
/// </summary>
public enum PayoutLineStatus
{
    ToReceive,
    Eligible,
    Held,
    InClosing,
    Paid,
    Canceled
}
