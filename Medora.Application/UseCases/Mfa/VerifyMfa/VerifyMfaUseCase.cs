using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public class VerifyMfaUseCase(
    ITrustedDeviceService trustedDeviceService,
    IUserQueries userQueries,
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService,
    IRedisService redisService)
{
    public async Task<VerifyMfaOutput> Verify(VerifyMfaInput input, string userId)
    {
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {
            // TODO: Implementar MFA com Authentication App
        }

        var code = await redisService.GetAsync($"mfa:{userId}") ?? throw new UnauthorizedAccessException();

        if (code != input.Code)
        {
            throw new UnauthorizedAccessException();
        }

        var deviceId = string.Empty;

        if (input.RememberDevice)
        {
            deviceId = await trustedDeviceService.TrustDeviceAsync(userId);
        }
        
        var accessToken = jwtService.GenerateAccessToken(userId);
        var refreshToken = await refreshTokenService.CreateAsync(userId);
        
        return new VerifyMfaOutput( accessToken, refreshToken,deviceId != string.Empty ? deviceId : null );
        
    }
}