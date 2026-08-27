namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public record VerifyMfaInput(string Code, bool RememberDevice);