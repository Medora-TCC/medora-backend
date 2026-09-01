namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public record VerifyMfaInput(string Code, string? UserId);