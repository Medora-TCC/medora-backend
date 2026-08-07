using Medora.Application.Interfaces.Services.Security;
using StackExchange.Redis;

namespace Medora.Infrastructure.Security;

public class TrustedDeviceService(IConnectionMultiplexer redis) : ITrustedDeviceService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private readonly IServer _redisSrv = redis.GetServer(redis.GetEndPoints().First());

    public Task<string> TrustDeviceAsync(string userId)
    {
        throw new NotImplementedException();
    }

    public Task<bool> VerifyTrustedDeviceAsync(string userId, string token)
    {
        throw new NotImplementedException();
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