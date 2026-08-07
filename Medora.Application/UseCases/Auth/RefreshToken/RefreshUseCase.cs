using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Auth.RefreshToken;

public class RefreshUseCase(IRefreshTokenService refreshTokenService, IJwtService jwtService, IUserQueries userQueries)
{
    public async Task<RefreshOutput> Refresh(RefreshInput input, string refreshToken)
    {
        var refresh = await refreshTokenService.RotateAsync(input.UserId, refreshToken);

        if (!refresh.valid || refresh.newToken == null)
        {
            throw new UnauthorizedAccessException();
        }
        var userRole = await userQueries.GetUserRole(input.UserId);
        
        var accessToken = jwtService.GenerateAccessToken(input.UserId, userRole?.RoleName!);

        return new RefreshOutput(accessToken, refresh.newToken);
    }
}