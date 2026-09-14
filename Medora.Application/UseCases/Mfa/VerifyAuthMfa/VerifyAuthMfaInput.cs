namespace Medora.Application.UseCases.Mfa.VerifyAuthMfa;

public record VerifyAuthMfaInput(
    string Code, 
    bool RememberDevice,
    string? UserId,
    string? UserAgent,
    string? IpAddress
    );