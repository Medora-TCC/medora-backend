namespace Medora.Application.UseCases.Mfa.VerifyAuthenticator;

public record VerifyAuthenticatorInput(string Code, string? UserId);