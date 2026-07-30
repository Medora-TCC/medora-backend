using Medora.Application.Interfaces.Security;

namespace Medora.Application.UseCases.Auth.RefreshToken;

public class RefreshUseCase(IRefreshTokenService refreshTokenService, IJwtService jwtService)
{
    public async Task<RefreshOutput> Refresh(RefreshInput input)
    {
        var refresh = await refreshTokenService.RotateAsync(input.UserId, input.RefreshToken!);

        if (!refresh.valid || refresh.newToken == null)
        {
            throw new UnauthorizedAccessException();
        }
        // TODO: buscar role no repository
        
        var accessToken = jwtService.GerarAcessToken(input.UserId);

        return new RefreshOutput(accessToken, refresh.newToken);
    }
}