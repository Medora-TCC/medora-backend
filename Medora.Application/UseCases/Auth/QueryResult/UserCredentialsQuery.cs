namespace Medora.Application.UseCases.Auth.QueryResult;

public record UserCredentialsQuery(string Id, string Email, string HashedPassword, bool IsActive);