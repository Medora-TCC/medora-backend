using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IPersonRepository
{
    Task Register(Person person);
    Task<Person?> GetByUserId(Guid userId);

    Task<Person?> GetByUserIdWithForeigner(Guid userId);
}
