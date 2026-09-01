using Medora.Application.Dtos.RefreshTokenService;

namespace Medora.Application.Interfaces.Services.Security;

public interface IRefreshTokenService
{
    Task<string> CreateAsync(string userId);
    
    Task<RotateAsyncDto> RotateAsync(string token);
    
    Task<bool> RevokeAsync(string tokenId);
    
    Task RevokeAllAsync(string userId);
}