using System.Text.Json;
using Medora.Application.Interfaces.Services.Security;
using Medora.Infrastructure.Security.Models;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;

namespace Medora.Infrastructure.Security;

public class RefreshTokenService(IConnectionMultiplexer redis, IConfiguration config) : IRefreshTokenService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private readonly IServer _redisSrv = redis.GetServer(redis.GetEndPoints().First());

    private TimeSpan Ttl =>
        TimeSpan.FromHours(int.TryParse(config["Jwt:RefreshTokenExpirationHours"], out var hours) ? hours : 1);

    public async Task<string> CreateAsync(string userId)
    {
        var tokenId = Guid.NewGuid().ToString();
        var key = Key(userId, tokenId);

        var payload = JsonSerializer.Serialize(
            new RefreshTokenPayload(userId, DateTime.UtcNow.Add(Ttl)));

        await _redisDb.StringSetAsync(key, payload, Ttl, When.NotExists);

        return tokenId;
    }

    public async Task<(bool valid, string? newToken)> RotateAsync(string userId, string token)
    {
        var key = Key(userId, token);
        var value = await _redisDb.StringGetAsync(key);

        if (value.IsNullOrEmpty)
        {
            await RevokeAllAsync(userId);
            return (false, null);
        }

        await _redisDb.KeyDeleteAsync(key);
        var newToken = await CreateAsync(userId);

        return (true, newToken);
    }

    public async Task<bool> RevokeAsync(string userId, string tokenId) =>
        await _redisDb.KeyDeleteAsync(Key(userId, tokenId));

    public async Task RevokeAllAsync(string userId)
    {
        var pattern = $"refresh:{userId}:*";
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

    private static string Key(string userId, string tokenId)
        => $"refresh:{userId}:{tokenId}";
}