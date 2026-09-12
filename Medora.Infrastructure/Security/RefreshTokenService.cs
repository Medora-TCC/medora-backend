using System.Text.Json;
using Medora.Application.Dtos.RefreshTokenService;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Security;
using Medora.Infrastructure.Security.Models;
using Microsoft.Extensions.Configuration;

namespace Medora.Infrastructure.Security;

public class RefreshTokenService(IRedisService redisService, IConfiguration config, IHashService hashService) : IRefreshTokenService
{
    private TimeSpan Ttl =>
        TimeSpan.FromHours(int.TryParse(config["Jwt:RefreshTokenExpirationHours"], out var hours) ? hours : 1);

    public async Task<string> CreateAsync(string userId)
    {
        var tokenId = Guid.NewGuid().ToString();
        var key = Key(userId, hashService.HashString(tokenId));

        var payload = JsonSerializer.Serialize(
            new RefreshTokenPayload(userId,DateTime.UtcNow.Add(Ttl)));

        await redisService.SetAsync(key, payload, Ttl);
        
        string token = $"{userId}:{tokenId}";

        return token;
    }

    public async Task<RotateAsyncDto> RotateAsync(string token)
    {
        var info = token.Split(':');
        
        var key = Key(info[1],hashService.HashString(info[1]));
        var value = await redisService.GetAsync(key);

        if (value is null)
        {
            await RevokeAsync(key);
            return new RotateAsyncDto(false, null, null);
        }
        
        var payload = JsonSerializer.Deserialize<RefreshTokenPayload>(value) ?? throw new UnauthorizedAccessException();

        await redisService.KeyDeleteAsync(key);
        var newToken = await CreateAsync(payload.UserId);

        return new RotateAsyncDto(true, newToken, payload.UserId);
    }

    public async Task<bool> RevokeAsync(string key) =>
        await redisService.KeyDeleteAsync(key);

    public async Task RevokeAllAsync(string userId)
    {
        var pattern = $"refresh:{userId}:*";
        
        await redisService.RevokeAllAsync(pattern);
    }

    private static string Key(string userId, string tokenId)
        => $"refresh:{userId}:{tokenId}";
}