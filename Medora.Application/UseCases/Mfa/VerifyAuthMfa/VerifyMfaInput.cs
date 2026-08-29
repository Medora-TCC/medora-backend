namespace Medora.Application.UseCases.Mfa.VerifyAuthMfa;

public record VerifyMfaInput(string Code, bool RememberDevice);