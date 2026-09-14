namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IUserBackupCodeQueries
{
    Task<bool?> IsBackupCodeUsed(string userId, string backupCode, CancellationToken cancellationToken = default);
}