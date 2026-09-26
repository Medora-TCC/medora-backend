using Medora.Application.UseCases.Auth.QueryResult;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IUserQueries
{
    Task<UserCredentialsQuery?> GetUserCredentials(string email);
    Task<string?> GetUserEmail(string userId);
    Task<UserRolesQuery?>  GetUserRole(string userId);
    Task<string?> GetUserTotpSecretKey(string userId);
    Task<bool?> IsEmailRegistered(string email);
    Task<bool?> VerifyAuthenticationApp(string userId);

    Task<string?> GetUserIdByEmail(string userId);
}