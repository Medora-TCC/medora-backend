using Medora.Application.Interfaces.Services.Security;

namespace Medora.Infrastructure.Security;

public class TrustedDeviceService: ITrustedDeviceService
{
    public Task<string> TrustDeviceAsync(string userId)
    {
        throw new NotImplementedException();
    }

    public Task<bool> VerifyTrustedDeviceAsync(string userId, string token)
    {
        throw new NotImplementedException();
    }

    public Task RevokeAllAsync(string userId)
    {
        throw new NotImplementedException();
    }
}