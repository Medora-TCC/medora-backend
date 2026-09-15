using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IMedicalRecordRepository
{
    Task<MedicalRecord?> GetForFinalizationAsync(long id, CancellationToken cancellationToken);
}
