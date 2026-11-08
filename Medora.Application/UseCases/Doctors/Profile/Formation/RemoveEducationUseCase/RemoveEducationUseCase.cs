using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.Formation.RemoveEducationUseCase;

public class RemoveEducationUseCase(
    IDoctorQueries doctorQueries,
    IDoctorEducationRepository educationRepository,
    IUnitOfWork unitOfWork)
{
    public async Task Execute(Guid userId, long educationId)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var education = await educationRepository.GetById(educationId);
        if (education is null || education.DoctorId != doctor.DoctorId)
            throw new NotFoundException("Formação não encontrada.");

        educationRepository.Remove(education);
        await unitOfWork.CommitAsync();
    }
}