using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Security;

namespace Medora.Application.UseCases.Auth.RefreshToken;

public class RefreshUseCase(IRefreshTokenService refreshTokenService, IJwtService jwtService, IUserQueries userQueries)
{
    public async Task<RefreshOutput> Refresh(RefreshInput input)
    {
        var refresh = await refreshTokenService.RotateAsync(input.UserId, input.RefreshToken!);

        if (!refresh.valid || refresh.newToken == null)
        {
            throw new UnauthorizedAccessException();
        }
        var userRole = await userQueries.GetUserRoles(input.UserId);
        
        var accessToken = jwtService.GenerateAccessToken(input.UserId, userRole?.RoleName!);

        return new RefreshOutput(accessToken, refresh.newToken);
    }
}