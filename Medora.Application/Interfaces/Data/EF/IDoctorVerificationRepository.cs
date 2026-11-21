using Medora.Application.Dtos.Verification;
using Medora.Application.UseCases.Doctors.RegistrationVerification;
using Medora.Domain.Enums;
using Medora.Domain.Models;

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

    Task SaveConclusiveResultAsync(Guid doctorId, DoctorStatus newStatus, DateTime now, CancellationToken ct);

    /// <summary>Agenda a próxima tentativa. Devolve null se o médico não estava com verificação em andamento.</summary>
    Task<InconclusiveVerificationResult?> SaveInconclusiveResultAsync(Guid doctorId, DateTime now, CancellationToken ct);
    
    Task<Doctor?> GetForVerificationAsync(Guid doctorId, CancellationToken ct);
    
    Task<IReadOnlyList<Guid>> ClaimRegistrationsToEnqueueAsync(
        int batchSize, DateTime now, DateTime staleCutOff, CancellationToken ct);
    
    Task<Doctor?> GetForCorrectionAsync(Guid userId, CancellationToken ct);
    
    Task<DoctorVerificationStatusOutput?> GetStatusAsync(Guid userId, CancellationToken ct);
}