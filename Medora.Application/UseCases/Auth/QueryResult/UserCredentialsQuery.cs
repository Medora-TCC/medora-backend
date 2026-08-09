namespace Medora.Application.UseCases.Auth.Queries;

public record UserCredentialsQuery(string Id, string Email, string HashedPassword);