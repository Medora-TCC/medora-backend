using Medora.Application.Interfaces.Services.Security;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Security;

public class RedisSessionRevocationStore(
    IConnectionMultiplexer redis,
    IConfiguration configuration,
    TimeProvider timeProvider) : ISessionRevocationStore
{
    private static string Key(Guid userId) => $"session:revoked-before:{userId}";

    public async Task RevokeAllAsync(Guid userId)
    {
        var now = timeProvider.GetUtcNow().ToUnixTimeSeconds();

        var accessTokenMinutes = configuration.GetValue("Jwt:AccessTokenExpirationMinutes", 60);

        await redis.GetDatabase().StringSetAsync(
            Key(userId),
            now,
            expiry: TimeSpan.FromMinutes(accessTokenMinutes));
    }

    public async Task<DateTimeOffset?> GetRevokedBeforeAsync(Guid userId)
    {
        var value = await redis.GetDatabase().StringGetAsync(Key(userId));
        return value.HasValue && long.TryParse(value.ToString(), out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
    }
}