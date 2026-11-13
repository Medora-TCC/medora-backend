using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class PrescriptionRepository(AppDbContext context) : IPrescriptionRepository
{
    public async Task AddAsync(Prescription prescription, CancellationToken cancellationToken) =>
        await context.Prescriptions.AddAsync(prescription, cancellationToken);

    public Task<Prescription?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        context.Prescriptions.FirstOrDefaultAsync(p => p.PublicId == publicId, cancellationToken);

    public Task<Prescription?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        context.Prescriptions.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
}
