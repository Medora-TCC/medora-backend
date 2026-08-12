using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Auth.RefreshToken;

public class RefreshUseCase(IRefreshTokenService refreshTokenService, IJwtService jwtService, IUserQueries userQueries)
{
    public async Task<RefreshOutput> Refresh(string refreshToken)
    {
        var refresh = await refreshTokenService.RotateAsync(refreshToken);

        if (!refresh.valid || refresh.newToken == null || refresh.userId == null)
        {
            throw new UnauthorizedAccessException();
        }

        var userRole = await userQueries.GetUserRole(refresh.userId);
        
        var accessToken = jwtService.GenerateAccessToken(refresh.userId, userRole?.RoleName!);

        return new RefreshOutput(accessToken, refresh.newToken);
    }
}