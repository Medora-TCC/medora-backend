using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IProfessionalRegistrationRepository
{
    Task Register(ProfessionalRegistration pr);
}
