using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.GetCrm;

public class GetProfessionalDataUseCase(IDoctorQueries doctorQueries)
{
    public async Task<ProfessionalDataResponse> Execute(Guid userId)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var registrations = await doctorQueries.GetProfessionalRegistrations(doctor.DoctorId);

        return new ProfessionalDataResponse(
            doctor.Status,
            registrations);
    }
}