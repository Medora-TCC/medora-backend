using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public class VerifyMfaUseCase(
    IOtpService otpService,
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

            if (!otpService.VerifyMfaCode(userSecretKey, input.Code)) throw new UnauthorizedAccessException();
        }
        else
        {
            var code = await redisService.GetAsync($"mfa:{userId}") ?? throw new UnauthorizedAccessException();

            if (code != input.Code) throw new UnauthorizedAccessException();

            await redisService.KeyDeleteAsync($"mfa:{userId}");
        }

        return new VerifyMfaOutput(true);
    }
}