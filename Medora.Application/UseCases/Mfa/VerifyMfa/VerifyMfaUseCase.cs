using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Mfa.VerifyAuthMfa;

namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public class VerifyMfaUseCase(
    IOtpService otpService,
    IEncryptionService encryptionService,
    IRedisService redisService,
    IUserQueries userQueries
)
{
    public async Task<VerifyMfaOutput> Verify(VerifyMfaInput input, string userId)
    {
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {

            var userSecretKey = await userQueries.GetUserTotpSecretKey(userId) ??
                                throw new UnauthorizedAccessException();
            
            var decryptedSecret = encryptionService.Decrypt(userSecretKey);

            if (!otpService.VerifyMfaCode(decryptedSecret, input.Code)) throw new MfaValidationFailureException();
        }
        else
        {
            var code = await redisService.GetAsync($"mfa:{userId}") ?? throw new MfaValidationFailureException();

            if (code != input.Code) throw new MfaValidationFailureException();

            await redisService.KeyDeleteAsync($"mfa:{userId}");
        }

        return new VerifyMfaOutput(true);
    }
}