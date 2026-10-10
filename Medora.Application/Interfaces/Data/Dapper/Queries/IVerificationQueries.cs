namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IVerificationQueries
{
    Task<IEnumerable<Guid>> GetExpiredDoctorVerification(CancellationToken ct);
}