using Medora.Application.UseCases.Auth.QueryResult;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IUserQueries
{
    Task<UserCredentialsQuery?> GetUserCredentials(string email);
    Task<UserRolesQuery?>  GetUserRole(string userId);
}