using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Mfa.VerifyAuthenticator;

public class VerifyAuthenticatorUseCase(
    IOtpService otpService,
    IEncryptionService encryptionService,
    IRedisService redisService,
    IUserRepository userRepository
)
{
    public async Task<VerifyAuthenticatorOutput> VerifyAuthenticator(VerifyAuthenticatorInput input)
    {
        if (input.UserId == null)
            throw new UnauthorizedAccessException();

        var encryptedSecret = await redisService.GetAsync(Key(input.UserId)) ??
                              throw new NotFoundException("Não existe configurações pedentes");

        var decryptedKey = encryptionService.Decrypt(encryptedSecret);

        var codeOk = otpService.VerifyMfaCode(decryptedKey, input.Code);

        if (!codeOk)
            throw new MfaValidationFailureException();

        await userRepository.UpdateTotpSecret(Guid.Parse(input.UserId), encryptedSecret);

        await redisService.KeyDeleteAsync(Key(input.UserId));

        return new VerifyAuthenticatorOutput(true);
    }

    private string Key(string userId)
    {
        return $"mfa:config:{userId}";
    }
}