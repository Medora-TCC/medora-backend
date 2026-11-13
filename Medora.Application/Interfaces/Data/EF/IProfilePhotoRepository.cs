using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IProfilePhotoRepository
{
    Task<ProfilePhoto?> GetByUserId(Guid userId);

    Task Add(ProfilePhoto photo);

    void Remove(ProfilePhoto photo);

    /// <summary>Usuário do médico aprovado, ou nulo se ele não aparece no app.</summary>
    Task<Guid?> GetListedDoctorUserId(Guid doctorId);

    Task<Guid?> GetPatientUserId(Guid patientId);

    /// <summary>Se o médico (pelo usuário) tem ou teve consulta com o paciente.</summary>
    Task<bool> DoctorAttendsPatient(Guid doctorUserId, Guid patientId);
}
