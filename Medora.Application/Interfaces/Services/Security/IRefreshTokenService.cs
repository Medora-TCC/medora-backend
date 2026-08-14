namespace Medora.Application.Interfaces.Services.Security;

public interface IRefreshTokenService
{
    Task<string> CreateAsync(string userId);
    
    Task<(bool valid, string? newToken, string? userId)> RotateAsync( string token);
    
    Task<bool> RevokeAsync(string tokenId);
    
    Task RevokeAllAsync(string userId);
}