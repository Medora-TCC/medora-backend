namespace Medora.Application.Interfaces.Services.Security;

public interface ITrustedDeviceService
{
    Task<string> TrustDeviceAsync(string userId, string userAgent, string? ipAddress);
    Task<bool> VerifyTrustedDeviceAsync(string userId, string? token);
    Task RevokeAllAsync(string userId);
}