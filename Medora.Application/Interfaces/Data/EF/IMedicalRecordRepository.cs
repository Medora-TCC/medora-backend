using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IMedicalRecordRepository
{
    Task<MedicalRecord?> GetForFinalizationAsync(long id, CancellationToken cancellationToken);

    Task<MedicalRecord?> GetByAppointmentIdAsync(long appointmentId, CancellationToken cancellationToken);

    Task AddAsync(MedicalRecord record, CancellationToken cancellationToken);
}
