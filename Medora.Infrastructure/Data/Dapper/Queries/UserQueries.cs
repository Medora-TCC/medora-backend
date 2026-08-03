using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Auth.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class UserQueries(ISqlConnectionFactory connectionFactory) : IUserQueries
{
    public async Task<UserCredentialsQuery?> GetUserCredentials(string email)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT u."Id", 
                           u."Email", 
                           u."HashedPassword"
                           FROM "Users" u
                           WHERE u."Email" = @Email
                           """;

        return await connection.QueryFirstOrDefaultAsync<UserCredentialsQuery>(sql, new { Email = email });
    }

    // TODO: verificar sobre unicidade de Role por usuário ou planejar uma forma de retornar a role correta dependendo da origem da requisição (mobile/web)
    public async Task<UserRolesQuery?> GetUserRoles(string userId)
    {
        using  var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT r."Name" as RoleName
                           FROM "UserRoles" ur
                           INNER JOIN "Roles" r ON ur."RoleId" = r."Id"
                           WHERE ur."UserId" = @UserId
                           """;

        return await connection.QueryFirstOrDefaultAsync<UserRolesQuery>(sql, new { UserId = userId });
    }
}