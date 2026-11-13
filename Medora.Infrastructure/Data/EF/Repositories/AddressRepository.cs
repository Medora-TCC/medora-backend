using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class AddressRepository(AppDbContext context) : IAddressRepository
{
    public async Task<Address?> GetByDoctorIdAsync(Guid doctorId)
    {
        return await context.Set<Address>()
            .AsNoTracking()
            .Where(ad => ad.DoctorId == doctorId)
            .OrderBy(ad => ad.Id)
            .FirstOrDefaultAsync();
    }
}