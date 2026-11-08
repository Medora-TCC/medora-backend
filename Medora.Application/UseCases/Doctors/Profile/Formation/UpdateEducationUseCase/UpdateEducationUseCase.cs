using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.Formation.UpdateEducationUseCase;

public class UpdateEducationUseCase(
    IDoctorQueries doctorQueries,
    IDoctorEducationRepository educationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task Execute(Guid userId, long educationId, EducationRequest request)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var education = await educationRepository.GetById(educationId);
        if (education is null || education.DoctorId != doctor.DoctorId)
            throw new NotFoundException("Formação não encontrada.");

        education.Update(
            request.Type,
            request.Institution,
            request.Course,
            MonthDate.Parse(request.StartDate, "Data de início"),
            MonthDate.ParseOptional(request.EndDate, "Data de término"),
            DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));

        await unitOfWork.CommitAsync();
    }
}