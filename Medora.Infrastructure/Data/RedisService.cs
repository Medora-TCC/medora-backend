using Medora.Application.Interfaces.Data;
using Medora.Domain.Enums;
using StackExchange.Redis;

namespace Medora.Infrastructure.Data;

public class RedisService(IConnectionMultiplexer redis): IRedisService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private readonly IServer _redisSrv = redis.GetServer(redis.GetEndPoints().First());
    
    public async Task<bool> SetAsync(string key, string value, TimeSpan? expiry = null, CacheCondition? condition = CacheCondition.NotExists)
    {
        var redisWhen = condition switch
        {
            CacheCondition.Always => When.Always,
            CacheCondition.Exists => When.Exists,
            CacheCondition.NotExists => When.NotExists,
            _ => When.Always
        };
        
        return await _redisDb.StringSetAsync(key, value, expiry, redisWhen);
    }

    public async Task<string?> GetAsync(string key)
    {
        var value =  await _redisDb.StringGetAsync(key);

        return value.HasValue ? value.ToString() : null;
    }

    public async Task<bool> KeyExpireAsync(string key, TimeSpan expiry)
    {
        return await _redisDb.KeyExpireAsync(key, expiry);
    }

    public async Task<bool> KeyDeleteAsync(string key)
    {
        return await _redisDb.KeyDeleteAsync(key);
    }

    public async Task RevokeAllAsync(string pattern)
    {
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
}