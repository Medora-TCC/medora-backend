namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IDoctorQueries
{
    public Task<Guid?> GetDoctorIdByUserId(Guid userId);
}
