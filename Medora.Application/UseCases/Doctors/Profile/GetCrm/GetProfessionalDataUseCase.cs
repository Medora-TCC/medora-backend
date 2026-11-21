using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Domain.Enums;
using Medora.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.GetCrm;

public class GetProfessionalDataUseCase(IDoctorQueries doctorQueries, TimeProvider timeProvider)
{
    public async Task<ProfessionalDataResponse> Execute(Guid userId)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var registrations = await doctorQueries.GetProfessionalRegistrations(doctor.DoctorId);

        return new ProfessionalDataResponse(
            doctor.Status,
            registrations,
            doctor.VerificationDate,
            CredentialVerification.BadgeAt(timeProvider.GetUtcNow().UtcDateTime, doctor.VerificationDate, doctor.Status  ));
    }
}