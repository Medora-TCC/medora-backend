using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IPrescriptionRepository
{
    Task AddAsync(Prescription prescription, CancellationToken cancellationToken);

    Task<Prescription?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken);

    Task<Prescription?> GetByIdAsync(long id, CancellationToken cancellationToken);
}
