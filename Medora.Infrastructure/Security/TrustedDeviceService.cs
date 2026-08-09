using System.Security.Cryptography;
using Medora.Application.Interfaces.Services.Security;
using StackExchange.Redis;

namespace Medora.Infrastructure.Security;

public class TrustedDeviceService(IConnectionMultiplexer redis, IHashService hashService) : ITrustedDeviceService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private readonly IServer _redisSrv = redis.GetServer(redis.GetEndPoints().First());

    public async Task<string> TrustDeviceAsync(string userId)
    {
        var randomBytes = new byte[32];
        
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        
        var deviceToken = Convert.ToHexString(randomBytes);
        var hashedToken = hashService.HashString(deviceToken);
        var key = Key(userId, hashedToken);

        await _redisDb.StringSetAsync(key, "", TimeSpan.FromDays(7), When.NotExists);

        return deviceToken;
    }

    public async Task<bool> VerifyTrustedDeviceAsync(string userId, string token)
    {
        var hashedToken = hashService.HashString(token);
        var key = Key(userId, hashedToken);
        
        return await _redisDb.KeyExpireAsync(key, TimeSpan.FromDays(7));
    }

    public async Task RevokeAllAsync(string userId)
    {
        var pattern = $"trusted_device:{userId}:*";
        var batchSize = 100;
        var batch = new List<RedisKey>(batchSize);

        await foreach (var key in _redisSrv.KeysAsync(pattern: pattern))
        {
            batch.Add(key);

            if (batch.Count >= batchSize)
            {
                await _redisDb.KeyDeleteAsync([.. batch]);
                batch.Clear();
            }
        }
        
        if (batch.Count > 0)
        {
            await _redisDb.KeyDeleteAsync(batch.ToArray());
        }
    }
    
    private static string Key(string userId, string deviceToken)
        => $"trusted_device:{userId}:{deviceToken}";
}