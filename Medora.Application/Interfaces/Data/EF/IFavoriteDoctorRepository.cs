using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IFavoriteDoctorRepository
{
    Task<List<Guid>> ListDoctorIds(Guid patientId);

    Task<bool> Exists(Guid patientId, Guid doctorId);

    Task<bool> DoctorIsListed(Guid doctorId);

    Task Add(FavoriteDoctor favorite);

    Task Remove(Guid patientId, Guid doctorId);
}
