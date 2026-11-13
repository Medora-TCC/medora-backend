using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Favorites;

/// <summary>
/// Médicos favoritos do paciente logado. A lista é só dele: nenhum outro endpoint expõe quem favoritou quem.
/// </summary>
public class FavoriteDoctorsUseCase(
    CurrentPatientHelper currentPatient,
    IFavoriteDoctorRepository favoriteRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<FavoriteDoctorsOutput> List(Guid userId)
    {
        var patientId = await currentPatient.ResolvePatientId(userId);

        return new FavoriteDoctorsOutput(await favoriteRepository.ListDoctorIds(patientId));
    }

    /// <summary>Marca o médico. Marcar de novo não dá erro.</summary>
    public async Task Add(Guid userId, Guid doctorId)
    {
        var patientId = await currentPatient.ResolvePatientId(userId);

        if (!await favoriteRepository.DoctorIsListed(doctorId))
            throw new NotFoundException("Médico não encontrado.");

        if (await favoriteRepository.Exists(patientId, doctorId))
            return;

        await favoriteRepository.Add(FavoriteDoctor.Create(patientId, doctorId));
        await unitOfWork.CommitAsync();
    }

    /// <summary>Desmarca apagando a linha (não guarda histórico de favoritos). Desmarcar de novo não dá erro.</summary>
    public async Task Remove(Guid userId, Guid doctorId)
    {
        var patientId = await currentPatient.ResolvePatientId(userId);

        await favoriteRepository.Remove(patientId, doctorId);
    }
}

public record FavoriteDoctorsOutput(IReadOnlyList<Guid> DoctorIds);
