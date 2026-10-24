using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class UserBackupCodeQueries(ISqlConnectionFactory connectionFactory) : IUserBackupCodeQueries
{
    public async Task<bool?> IsBackupCodeUsed(string userId, string backupCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                                SELECT uc."IsUsed"
                                FROM "UserBackupCodes" uc
                                WHERE uc."UserId" = @UserId
                                AND uc."Code" = @BackupCode
                           """;

        return await connection.ExecuteScalarAsync<bool?>(
            new CommandDefinition(
                sql,
                new { UserId = Guid.Parse(userId), BackupCode = backupCode },
                cancellationToken: cancellationToken
            ));
    }
}