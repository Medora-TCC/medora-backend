using System.Text.Json;
using Medora.Application.Interfaces.Security;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;

namespace Medora.Infrastructure.Security;

public class RefreshTokenService(IConnectionMultiplexer redis, IConfiguration config) : IRefreshTokenService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private readonly IServer _redisSrv = redis.GetServer(redis.GetEndPoints().First());

    private TimeSpan Ttl =>
        TimeSpan.FromHours(int.TryParse(config["Jwt:RefreshTokenExpirationHours"], out var hours) ? hours : 1);

    public async Task<string> CriarAsync(string userId)
    {
        var tokenId = Guid.NewGuid().ToString();
        var chave = Chave(userId, tokenId);

        // TODO: Verificar necessidade de adição de um DTO específico
        var payload = JsonSerializer.Serialize(
            new { userId, exp = DateTime.UtcNow.Add(Ttl) });

        await _redisDb.StringSetAsync(chave, payload, Ttl, When.NotExists);

        return tokenId;
    }

    public async Task<(bool valido, string? userId)> RotacionarAsync(string userId, string token)
    {
        var chave = Chave(userId, token);
        var valor = await _redisDb.StringGetAsync(chave);

        if (valor.IsNullOrEmpty)
        {
            await RevogarTodosAsync(userId);
            return (false, null);
        }

        await _redisDb.KeyDeleteAsync(chave);
        var novoToken = await CriarAsync(userId);

        return (true, novoToken);
    }

    public async Task<bool> RevogarAsync(string userId, string tokenId) =>
        await _redisDb.KeyDeleteAsync(Chave(userId, tokenId));

    public async Task RevogarTodosAsync(string userId)
    {
        var chaves = _redisSrv.Keys(pattern: $"refresh:{userId}:*").ToArray();
        if (chaves.Length > 0)
            await _redisDb.KeyDeleteAsync(chaves);
    }

    private static string Chave(string userId, string tokenId)
        => $"refresh:{userId}:{tokenId}";
}