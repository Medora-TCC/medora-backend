using System.Globalization;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Security;
using Microsoft.Extensions.Configuration;

namespace Medora.Infrastructure.Security;

public class RedisSessionRevocationStore(
    IRedisService redisService,
    IConfiguration config,
    TimeProvider timeProvider) : ISessionRevocationStore
{
    private TimeSpan Ttl =>
        TimeSpan.FromMinutes((int.TryParse(config["Jwt:AccessTokenExpirationMinutes"], out var minutes) ? minutes : 15) + 5);

    private static string Key(Guid userId) => $"session:revoked-before:{userId}";

    public async Task RevokeAllAsync(Guid userId)
    {
        var key = Key(userId);
        var now = timeProvider.GetUtcNow().ToUnixTimeSeconds();

        await redisService.KeyDeleteAsync(key);
        await redisService.SetAsync(key, now.ToString(CultureInfo.InvariantCulture), Ttl);
    }

    public async Task<DateTimeOffset?> GetRevokedBeforeAsync(Guid userId)
    {
        var value = await redisService.GetAsync(Key(userId));
        return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
    }
}