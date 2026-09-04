namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public record VerifyMfaOutput(string AccessToken, string RefreshToken, string? TrustedDeviceToken);