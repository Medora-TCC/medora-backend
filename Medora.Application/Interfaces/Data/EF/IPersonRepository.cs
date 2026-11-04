using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IPersonRepository
{
    Task Register(Person person);

    // Pessoa rastreada pelo EF, para editar o perfil do paciente logado
    Task<Person?> GetPatientPersonByUserId(Guid userId);

    Task<Person?> GetByUserId(Guid userId);

    Task<Person?> GetByUserIdWithForeigner(Guid userId);
}
