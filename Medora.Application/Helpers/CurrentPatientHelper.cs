using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.Helpers;

public class CurrentPatientHelper(IPatientQueries patientQueries)
{
    public async Task<Guid> ResolvePatientId(Guid userId)
    {
        return await patientQueries.GetPatientIdByUserId(userId) ?? throw new UnauthorizedAccessException();
    }
}
