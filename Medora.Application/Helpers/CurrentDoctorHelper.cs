using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.Helpers;

public class CurrentDoctorHelper(IDoctorQueries doctorQueries)
{
    public async Task<Guid> ResolveDoctorId(Guid userId)
    {
        return await doctorQueries.GetDoctorIdByUserId(userId) ?? throw new UnauthorizedAccessException();
    }
}
