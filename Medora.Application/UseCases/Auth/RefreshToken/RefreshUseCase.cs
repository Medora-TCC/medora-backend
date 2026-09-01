using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Auth.RefreshToken;

public class RefreshUseCase(IRefreshTokenService refreshTokenService, IJwtService jwtService, IUserQueries userQueries)
{
    public async Task<RefreshOutput> Refresh(RefreshInput input)
    {
        
        if(input.RefreshToken == null)
            throw new UnauthorizedAccessException();
        
        var refresh = await refreshTokenService.RotateAsync(input.RefreshToken);

        if (!refresh.Valid || refresh.NewToken == null || refresh.UserId == null)
        {
            throw new UnauthorizedAccessException();
        }

        var userRole = await userQueries.GetUserRole(refresh.UserId);
        
        var accessToken = jwtService.GenerateAccessToken(refresh.UserId, userRole!.RoleName);

        return new RefreshOutput(accessToken, refresh.NewToken);
    }
}