namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPatientQueries
{
    public Task<Guid?> GetPatientIdByUserId(Guid userId);
}
