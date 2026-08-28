namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public record VerifyAuthMfaOutput(string AccessToken, string RefreshToken, string? TrustedDeviceToken);