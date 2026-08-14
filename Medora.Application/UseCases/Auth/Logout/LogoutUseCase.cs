using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Auth.Logout;

public class LogoutUseCase(IRefreshTokenService refreshTokenService)
{
    public async Task Logout(LogoutInput input)
    {
        await refreshTokenService.RevokeAllAsync(input.UserId);
    }
}