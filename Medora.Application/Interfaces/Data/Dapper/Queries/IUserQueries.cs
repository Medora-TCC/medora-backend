using Medora.Application.UseCases.Auth.Queries;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IUserQueries
{
    Task<UserCredentialsQuery?> GetUserCredentials(string email);
    Task<UserRolesQuery?>  GetUserRoles(string userId);
}