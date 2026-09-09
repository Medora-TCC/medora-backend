namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public record VerifyMfaOutput(bool IsVerified, string MfaToken);