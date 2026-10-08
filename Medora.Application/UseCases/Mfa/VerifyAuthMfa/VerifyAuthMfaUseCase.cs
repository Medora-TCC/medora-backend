using Medora.Application.Common.Extensions;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Mfa.VerifyAuthMfa;

public class VerifyAuthMfaUseCase(
    ITrustedDeviceService trustedDeviceService,
    IOtpService otpService,
    IRedisService redisService,
    IEncryptionService encryptionService,
    IUserQueries userQueries,
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService,
    IEmailDispatcherService emailDispatcherService)

{
    public async Task<VerifyAuthMfaOutput> Verify(VerifyAuthMfaInput input)
    {
        if(input.UserId == null) 
            throw new UnauthorizedAccessException();
        
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(input.UserId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {

            var userSecretKey = await userQueries.GetUserTotpSecretKey(input.UserId) ??
                                throw new UnauthorizedAccessException();
            
            var decryptedSecret = encryptionService.Decrypt(userSecretKey);

            if (!otpService.VerifyMfaCode(decryptedSecret, input.Code)) throw new MfaValidationFailureException();
        }
        else
        {
            var code = await redisService.GetAsync($"{MfaAction.Login.ToValue()}:{input.UserId}") ?? throw new UnauthorizedAccessException();

            if (code != input.Code) throw new MfaValidationFailureException();

            await redisService.KeyDeleteAsync($"{MfaAction.Login.ToValue()}:{input.UserId}");
        }

        var deviceId = string.Empty;

        if (input.RememberDevice) deviceId = await trustedDeviceService.TrustDeviceAsync(input.UserId, input.UserAgent, input.IpAddress);

        var role = await userQueries.GetUserRole(input.UserId);
        
        var accessToken = jwtService.GenerateAccessToken(input.UserId, role!.RoleName);
        var refreshToken = await refreshTokenService.CreateAsync(input.UserId);
        
        var email = await userQueries.GetUserEmail(input.UserId);
        
        if(email is not null)
            await emailDispatcherService.SendNewLoginEmailAlert(email, input.UserAgent, input.IpAddress);

        return new VerifyAuthMfaOutput(accessToken, refreshToken, deviceId != string.Empty ? deviceId : null);
    }
}