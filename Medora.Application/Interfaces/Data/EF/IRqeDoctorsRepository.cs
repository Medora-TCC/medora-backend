using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IRqeDoctorsRepository
{
    Task Register(RqeDoctor rqeDoctor);

    Task UpdatePriorities(Guid userId, IReadOnlyList<long> orderedSpecialtyIds);
}
