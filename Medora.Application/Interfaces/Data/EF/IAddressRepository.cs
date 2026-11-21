using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAddressRepository
{
    Task<Address?> GetByDoctorIdAsync(Guid doctorId);

    // rastreado pelo EF, para alterar e salvar no commit
    Task<Address?> GetForUpdateByDoctorIdAsync(Guid doctorId);

    Task AddAsync(Address address);
}
