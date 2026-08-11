using System.Security.Cryptography;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Infrastructure.Security;

public class TrustedDeviceService(IRedisService redisService, IHashService hashService) : ITrustedDeviceService
{
    public async Task<string> TrustDeviceAsync(string userId)
    {
        var randomBytes = new byte[32];
        
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        
        var deviceToken = Convert.ToHexString(randomBytes);
        var hashedToken = hashService.HashString(deviceToken);
        var key = Key(userId, hashedToken);

        await redisService.SetAsync(key, "", TimeSpan.FromDays(7));

        return deviceToken;
    }

    public async Task<bool> VerifyTrustedDeviceAsync(string userId, string? token)
    {
        var hashedToken = hashService.HashString(token);
        var key = Key(userId, hashedToken);
        
        return await redisService.KeyExpireAsync(key, TimeSpan.FromDays(7));
    }

    public async Task RevokeAllAsync(string userId)
    {
        var pattern = $"trusted_device:{userId}:*";
        
        await redisService.RevokeAllAsync(pattern);
    }
    
    private static string Key(string userId, string deviceToken)
        => $"trusted_device:{userId}:{deviceToken}";
}