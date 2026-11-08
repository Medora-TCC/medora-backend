using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;

public class GetPublicProfileUseCase(IDoctorQueries doctorQueries)
{
    public async Task<PublicProfileResponse> Execute(Guid userId)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        return await doctorQueries.GetPublicProfile(doctor.DoctorId);
    }
}