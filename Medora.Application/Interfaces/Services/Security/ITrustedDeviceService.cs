namespace Medora.Application.Interfaces.Services.Security;

public interface ITrustedDeviceService
{
    Task<string> TrustDeviceAsync(string userId);
    Task<bool> VerifyTrustedDeviceAsync(string userId, string? token);
    Task RevokeAllAsync(string userId);
}