namespace Medora.Application.Interfaces.Services.Security;

public interface IRefreshTokenService
{
    Task<string> CreateAsync(string userId);
    
    Task<(bool valid, string? newToken)> RotateAsync(string userId, string token);
    
    Task<bool> RevokeAsync(string userId, string tokenId);
    
    Task RevokeAllAsync(string userId);
}