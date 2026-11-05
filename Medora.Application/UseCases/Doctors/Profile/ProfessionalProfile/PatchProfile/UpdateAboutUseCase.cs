using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.PatchProfile;

public class UpdateAboutUseCase(IDoctorRepository doctorRepository, IUnitOfWork unitOfWork)
{
    public async Task Execute(Guid userId, UpdateAboutRequest request)
    {
        var doctor = await doctorRepository.GetByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        doctor.UpdateAbout(request.Bio, request.Languages);
        await unitOfWork.CommitAsync();
    }
}