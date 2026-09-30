using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Auth.QueryResult;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class UserQueries(ISqlConnectionFactory connectionFactory) : IUserQueries
{
    public async Task<UserCredentialsQuery?> GetUserCredentials(string email)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT u."Id"::text as "Id", 
                           u."Email", 
                           u."HashedPassword"
                           FROM "Users" u
                           WHERE u."Email" = @Email
                           AND u."IsActive" = TRUE
                           """;

        return await connection.QueryFirstOrDefaultAsync<UserCredentialsQuery>(sql, new { Email = email });
    }

    public async Task<string?> GetUserEmail(string userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT u."Email"
                           FROM "Users" u
                           WHERE u."Id" = @UserId
                           AND u."IsActive" = TRUE
                           """;

        return await connection.QueryFirstOrDefaultAsync<string>(sql, new { UserId = Guid.Parse(userId) });
    }

    public async Task<UserRolesQuery?> GetUserRole(string userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT r."Name" as RoleName
                           FROM "Users" u
                           INNER JOIN "Roles" r ON u."RoleId" = r."Id"
                           WHERE u."Id" = @UserId
                           AND u."IsActive" = TRUE
                           """;

        return await connection.QueryFirstOrDefaultAsync<UserRolesQuery>(sql, new { UserId = Guid.Parse(userId) });
    }

    public async Task<string?> GetUserTotpSecretKey(string userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT u."TotpSecret"
                           FROM "Users" u
                           Where u."Id" = @UserId
                           AND u."IsActive" = TRUE
                           """;

        return await connection.QueryFirstOrDefaultAsync<string?>(sql, new { UserId = Guid.Parse(userId) });
    }

    public async Task<bool?> IsEmailRegistered(string email)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT (u."Email" IS NOT NULL) AS "IsEmailRegistered"
                           FROM "Users" u
                           Where u."Email" = @Email
                           AND u."IsActive" = TRUE
                           """;

        return await connection.QueryFirstOrDefaultAsync<bool?>(sql, new { Email = email });
    }

    public async Task<bool?> VerifyAuthenticationApp(string userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT (u."TotpSecret" IS NOT NULL) AS "UseAuthenticationApp"
                           FROM "Users" u
                           WHERE u."Id" = @UserId
                           AND u."IsActive" = TRUE
                           """;

        return await connection.QueryFirstOrDefaultAsync<bool?>(sql, new { UserId = Guid.Parse(userId) });
    }

    public async Task<string?> GetUserIdByEmail(string email)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT ""{nameof(User.Id)}""::text FROM ""Users"" 
        WHERE ""{nameof(User.Email)}"" = @Email
        AND ""{nameof(User.DeletedAt)}"" IS NULL"
            ;

        return await connection.QueryFirstOrDefaultAsync<string>(sql, new { Email = email });
    }

    public async Task<bool> IsEmailVerifiedById(string userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $@"
        SELECT ""{nameof(User.IsEmailVerified)}"" 
        FROM ""Users"" 
        WHERE ""{nameof(User.Id)}"" = @UserId";

        return await connection.QueryFirstOrDefaultAsync<bool>(sql, new { UserId = userId});
    }
}