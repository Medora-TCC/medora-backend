using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAddressRepository
{
    Task<Address?> GetByDoctorIdAsync(Guid doctorId);
}