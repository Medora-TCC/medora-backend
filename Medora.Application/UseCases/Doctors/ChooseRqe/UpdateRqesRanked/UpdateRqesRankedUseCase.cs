using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Doctors.ChooseRqe.UpdateRqesRanked.dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.ChooseRqe.UpdateRqesRanked;

public class UpdateRqesRankedUseCase(
    IRqesDoctorsQueries rqesDoctorsQueries,
    IRqeDoctorsRepository rqeDoctorRepository)
{
    private const int MaxMainSpecialties = 3;

    public async Task Execute(Guid userId, IReadOnlyList<long> specialtyIds)
    {
        if (specialtyIds is null || specialtyIds.Count == 0)
            throw new ArgumentException("Selecione pelo menos uma especialidade.");

        if (specialtyIds.Count > MaxMainSpecialties)
            throw new ArgumentException($"Selecione no máximo {MaxMainSpecialties} especialidades.");

        if (specialtyIds.Distinct().Count() != specialtyIds.Count)
            throw new ArgumentException("Especialidade repetida na seleção.");

        var doctor = await rqesDoctorsQueries.GetRqesToChoose(userId.ToString())
            ?? throw new NotFoundException("Médico não encontrado.");

        var ownedSpecialtyIds = doctor.Rqes.Select(r => r.SpecialtyId).ToHashSet();
        if (!specialtyIds.All(ownedSpecialtyIds.Contains))
            throw new ArgumentException("Especialidade não pertence ao médico.");

        await rqeDoctorRepository.UpdatePriorities(userId, specialtyIds);
    }
}
