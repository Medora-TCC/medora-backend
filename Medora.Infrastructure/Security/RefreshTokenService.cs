using System.Text.Json;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Security;
using Medora.Infrastructure.Security.Models;
using Microsoft.Extensions.Configuration;

namespace Medora.Infrastructure.Security;

public class RefreshTokenService(IRedisService redisService, IConfiguration config) : IRefreshTokenService
{
    private TimeSpan Ttl =>
        TimeSpan.FromHours(int.TryParse(config["Jwt:RefreshTokenExpirationHours"], out var hours) ? hours : 1);

    public async Task<string> CreateAsync(string userId)
    {
        var tokenId = Guid.NewGuid().ToString();
        var key = Key(userId, tokenId);

        var payload = JsonSerializer.Serialize(
            new RefreshTokenPayload(userId, DateTime.UtcNow.Add(Ttl)));

        await redisService.SetAsync(key, payload, Ttl);

        return tokenId;
    }

    public async Task<(bool valid, string? newToken)> RotateAsync(string userId, string token)
    {
        var key = Key(userId, token);
        var value = await redisService.GetAsync(key);

        if (value is null)
        {
            await RevokeAllAsync(userId);
            return (false, null);
        }

        await redisService.KeyDeleteAsync(key);
        var newToken = await CreateAsync(userId);

        return (true, newToken);
    }

    public async Task<bool> RevokeAsync(string userId, string tokenId) =>
        await redisService.KeyDeleteAsync(Key(userId, tokenId));

    public async Task RevokeAllAsync(string userId)
    {
        var pattern = $"refresh:{userId}:*";
        
        await redisService.RevokeAllAsync(pattern);
    }

    private static string Key(string userId, string tokenId)
        => $"refresh:{userId}:{tokenId}";
}