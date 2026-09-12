using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class UserRecoveryCodeQueries(ISqlConnectionFactory connectionFactory) : IUserRecoveryCodeQueries
{
    public async Task<bool?> IsRecoveryCodeUsed(string userId, string recoveryCode,
        CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                                SELECT uc."IsUsed"
                                FROM "UserRecoveryCodes" uc
                                WHERE uc."UserId" = @UserId
                                AND uc."Code" = @RecoveryCode
                           """;

        return await connection.ExecuteScalarAsync<bool?>(
            new CommandDefinition(
                sql,
                new { UserId = userId, RecoveryCode = recoveryCode },
                cancellationToken: cancellationToken
            ));
    }
}