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
        bool includeNeverQueued,
        CancellationToken ct);

    Task<DoctorVerificationData?> GetVerificationDataAsync(Guid id, CancellationToken ct);

    Task SaveConclusiveResultAsync(Guid doctorId, DoctorStatus newStatus, DateTime now, CancellationToken ct);

    /// <summary>Agenda a próxima tentativa. Devolve null se o médico não estava com verificação em andamento.</summary>
    Task<InconclusiveVerificationResult?> SaveInconclusiveResultAsync(Guid doctorId, DateTime now, CancellationToken ct);
}