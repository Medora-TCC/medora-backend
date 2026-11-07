using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.Formation.AddEducationUseCase;

public class AddEducationUseCase(
    IDoctorQueries doctorQueries,
    IDoctorEducationRepository educationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<long> Execute(Guid userId, EducationRequest request)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var education = DoctorEducation.Create(
            doctor.DoctorId,
            request.Type,
            request.Institution,
            request.Course,
            MonthDate.Parse(request.StartDate, "Data de início"),
            MonthDate.ParseOptional(request.EndDate, "Data de término"),
            DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));

        await educationRepository.Add(education);
        await unitOfWork.CommitAsync();

        return education.Id;
    }
}