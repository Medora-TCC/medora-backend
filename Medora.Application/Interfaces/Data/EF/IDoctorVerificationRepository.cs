using Medora.Application.Dtos.Verification;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDoctorVerificationRepository
{
    Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(
        int batchSize,
        DateTime cutoffDate,
        DateTime staleCutoff,
        DateTime now,
        CancellationToken ct);

    Task<DoctorVerificationData?> GetVerificationDataAsync(Guid id, CancellationToken ct);
}