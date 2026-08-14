using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.Data;

public interface IRedisService
{
    public Task<bool> SetAsync(string key, string value, TimeSpan? expiry = null, CacheCondition? condition = CacheCondition.NotExists);
    public Task<string?> GetAsync(string key);
    public Task<bool> KeyExpireAsync(string key, TimeSpan expiry);
    public Task<bool> KeyDeleteAsync(string key);
    public Task RevokeAllAsync(string pattern);
}