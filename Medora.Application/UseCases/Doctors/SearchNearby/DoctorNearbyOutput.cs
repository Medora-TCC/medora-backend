using Medora.Domain.Enums;
using Medora.Domain.Shared;

namespace Medora.Application.UseCases.Doctors.SearchNearby;

public sealed record DoctorNearbyOutput(
    Guid DoctorId,
    string DoctorName,
    string? Specialty,
    double DistanceMeters,
    string AddressSummary,
    // data da última confirmação do CRM/RQE no conselho (UTC); nula se nunca houve
    DateTime? VerificationDate,
    // selo calculado a partir da data acima; nulo se nunca houve verificação
    VerificationBadge? VerificationBadge)
{
    public static DoctorNearbyOutput From(DoctorProximityQuery row, DateTime now) => new(
        row.DoctorId,
        row.DoctorName,
        row.Specialty,
        row.DistanceMeters,
        row.AddressSummary,
        row.VerificationDate,
        CredentialVerification.BadgeAt(now, row.VerificationDate));
}
