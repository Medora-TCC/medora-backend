using Medora.Application.Dtos.Verification;
using Medora.Domain.Enums;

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

    Task SaveVerificationResultAsync(Guid doctorId, DoctorStatus newStatus, DateTime timestamp, CancellationToken ct);
}