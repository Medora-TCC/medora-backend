namespace Medora.Application.UseCases.Auth.Login;

public record LoginOutput(string AccessToken, string RefreshToken);