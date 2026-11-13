namespace Medora.Domain.Enums;

/// <summary>
/// Selo de verificação mostrado ao paciente, conforme o tempo desde a última confirmação do CRM/RQE.
/// </summary>
public enum VerificationBadge
{
    Verified,
    PendingReverification,
    Suspended
}
