namespace Medora.Domain.Enums;

public enum VerificationStatus
{
    Completed,
    Pending,

    // A última tentativa não teve resposta conclusiva; aguarda NextVerificationAttemptAt para tentar de novo.
    Inconclusive
}