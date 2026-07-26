namespace Medora.Application.Interfaces.Security;

public interface IRefreshTokenService
{
    Task<string> CriarAsync(string userId);
    
    Task<(bool valido, string? userId)> RotacionarAsync(string userId, string token);
    
    Task<bool> RevogarAsync(string userId, string tokenId);
    
    Task RevogarTodosAsync(string userId);
}