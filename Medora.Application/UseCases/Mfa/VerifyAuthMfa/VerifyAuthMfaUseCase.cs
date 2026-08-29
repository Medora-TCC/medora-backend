using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Mfa.VerifyAuthMfa;

public class VerifyAuthMfaUseCase(
    ITrustedDeviceService trustedDeviceService,
    IOtpService otpService,
    IRedisService redisService,
    IEncryptionService encryptionService,
    IUserQueries userQueries,
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService)

{
    public async Task<VerifyAuthMfaOutput> Verify(VerifyMfaInput input, string userId, string userAgent, string? ipAddress)
    {
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {

            var userSecretKey = await userQueries.GetUserTotpSecretKey(userId) ??
                                throw new UnauthorizedAccessException();
            
            var decryptedSecret = encryptionService.Decrypt(userSecretKey);

            if (!otpService.VerifyMfaCode(decryptedSecret, input.Code)) throw new UnauthorizedAccessException();
        }
        else
        {
            var code = await redisService.GetAsync($"mfa:{userId}") ?? throw new UnauthorizedAccessException();

            if (code != input.Code) throw new UnauthorizedAccessException();

            await redisService.KeyDeleteAsync($"mfa:{userId}");
        }

        var deviceId = string.Empty;

        if (input.RememberDevice) deviceId = await trustedDeviceService.TrustDeviceAsync(userId, userAgent, ipAddress);

        var accessToken = jwtService.GenerateAccessToken(userId);
        var refreshToken = await refreshTokenService.CreateAsync(userId);

        return new VerifyAuthMfaOutput(accessToken, refreshToken, deviceId != string.Empty ? deviceId : null);
    }
}