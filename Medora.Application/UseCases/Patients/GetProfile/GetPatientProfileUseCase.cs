using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Patients.GetProfile;

public class GetPatientProfileUseCase(IPatientQueries patientQueries)
{
    public async Task<PatientProfileOutput> Execute(Guid userId)
    {
        return await patientQueries.GetProfileByUserId(userId)
            ?? throw new NotFoundException("Paciente não encontrado.");
    }
}
