using Medora.Domain.Enums;

namespace Medora.Domain.Shared;

/// <summary>
/// Escada de degradação do selo: as credenciais valem por <see cref="ValidityDays"/> dias após a
/// última confirmação no conselho; depois disso há <see cref="ToleranceDays"/> dias de tolerância
/// para a reverificação terminar antes de o selo sair.
/// </summary>
public static class CredentialVerification
{
    public const int ValidityDays = 30;
    public const int ToleranceDays = 3;

    private static readonly TimeSpan Validity = TimeSpan.FromDays(ValidityDays);
    private static readonly TimeSpan ValidityWithTolerance = TimeSpan.FromDays(ValidityDays + ToleranceDays);

    /// <summary>
    /// Selo do médico no instante <paramref name="now"/>. Nulo quando ele nunca foi verificado.
    /// </summary>
    public static VerificationBadge? BadgeAt(DateTime now, DateTime? verifiedAt, DoctorStatus? status = null )
    {
        if (verifiedAt is not { } date)
            return null;
        
        if(status == DoctorStatus.Rejected)
            return VerificationBadge.Suspended;

        var elapsed = now - date;

        if (elapsed <= Validity)
            return VerificationBadge.Verified;

        if (elapsed <= ValidityWithTolerance)
            return VerificationBadge.PendingReverification;

        return VerificationBadge.Suspended;
    }

    /// <summary>
    /// Só aparece na busca e recebe agendamentos quem está aprovado e já foi verificado ao menos uma vez.
    /// O selo suspenso não tira o médico da busca.
    /// </summary>
    public static bool IsPubliclyVisible(DoctorStatus status, DateTime? verifiedAt) =>
        status == DoctorStatus.Approved && verifiedAt is not null;
}
