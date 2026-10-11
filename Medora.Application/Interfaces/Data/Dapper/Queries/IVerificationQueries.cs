namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IVerificationQueries
{
    Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(
        int batchSize,
        DateTime cutoffDate,
        DateTime staleCutoff,
        DateTime now,
        CancellationToken ct);
}