using Medora.Application.Common.Extensions;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Security;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Mfa.VerifyMfa;

public class VerifyMfaUseCase(
    IOtpService otpService,
    IEncryptionService encryptionService,
    IMfaStepUpService mfaStepUpService,
    IRedisService redisService,
    IUserQueries userQueries
)
{
    public async Task<VerifyMfaOutput> Verify(VerifyMfaInput input)
    {
        if (input.UserId == null)
            throw new UnauthorizedAccessException();

        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(input.UserId) ?? throw new UnauthorizedAccessException();

        if (!Enum.TryParse<MfaAction>(input.Action, ignoreCase: true, out var action)
            || !Enum.IsDefined(action))
            throw new MfaIncorrectTokenException();

        if (useAuthenticationApp)
        {
            var userSecretKey = await userQueries.GetUserTotpSecretKey(input.UserId) ??
                                throw new UnauthorizedAccessException();

            var decryptedSecret = encryptionService.Decrypt(userSecretKey);

            if (!otpService.VerifyMfaCode(decryptedSecret, input.Code)) throw new MfaValidationFailureException();
        }
        else
        {
            var code = await redisService.GetAsync($"{action.ToValue()}:{input.UserId}") ??
                       throw new MfaValidationFailureException();

            if (code != input.Code) throw new MfaValidationFailureException();

            await redisService.KeyDeleteAsync($"mfa:{input.UserId}");
        }

        var token = await mfaStepUpService.GenerateMfaStepUpTokenAsync(input.UserId, action);

        return new VerifyMfaOutput(true, token);
    }
}