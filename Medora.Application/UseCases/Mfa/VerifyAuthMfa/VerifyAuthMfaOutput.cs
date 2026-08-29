namespace Medora.Application.UseCases.Mfa.VerifyAuthMfa;

public record VerifyAuthMfaOutput(string AccessToken, string RefreshToken, string? TrustedDeviceToken);