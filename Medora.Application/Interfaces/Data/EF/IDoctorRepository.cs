using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDoctorRepository
{
    Task Register(Doctor doctor);

    Task<Doctor?> GetByUserId(Guid userId);
}
