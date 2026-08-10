using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Auth.QueryResult;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class UserQueries(ISqlConnectionFactory connectionFactory) : IUserQueries
{
    public async Task<UserCredentialsQuery?> GetUserCredentials(string email)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT u."Id", 
                           u."Email", 
                           u."HashedPassword",
                           r."Name"
                           FROM "Users" u
                           INNER JOIN "Roles" r ON u."RoleId" = r."Id"
                           WHERE u."Email" = @Email
                           """;

        return await connection.QueryFirstOrDefaultAsync<UserCredentialsQuery>(sql, new { Email = email });
    }
    
    public async Task<UserRolesQuery?> GetUserRole(string userId)
    {
        using  var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT r."Name" as RoleName
                           FROM "Users" u
                           INNER JOIN "Roles" r ON u."RoleId" = r."Id"
                           WHERE u."UserId" = @UserId
                           """;

        return await connection.QueryFirstOrDefaultAsync<UserRolesQuery>(sql, new { UserId = userId });
    }

    public async Task<bool?> VerifyAuthenticationApp(string userId)
    {
        using  var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT (u."TwoFactorSecretKey" IS NOT NULL) AS "UseAuthenticationApp"
                           FROM "Users" u
                           WHERE u."UserId" = @UserId
                           """;

        return await connection.QueryFirstOrDefaultAsync<bool?>(sql, new { UserId = userId });
    }
}