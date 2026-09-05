namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IUserRecoveryCodeQueries
{
    Task<bool?> IsRecoveryCodeUsed(string userId, string recoveryCode, CancellationToken cancellationToken = default);
}