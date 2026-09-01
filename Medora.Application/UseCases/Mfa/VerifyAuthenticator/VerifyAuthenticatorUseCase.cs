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
    public async Task<VerifyAuthenticatorOutput> VerifyAuthenticator(VerifyAuthenticatorInput input, string userId)
    {
        var encryptedSecret = await redisService.GetAsync(Key(userId)) ?? throw new NotFoundException("Não existe configurações pedentes");
        
        var decryptedKey = encryptionService.Decrypt(encryptedSecret);
        
        var codeOk = otpService.VerifyMfaCode(decryptedKey, input.Code);

        if (!codeOk)
            throw new MfaValidationFailureException();

        await userRepository.UpdateTotpSecret(Guid.Parse(userId), encryptedSecret);
        
        await redisService.KeyDeleteAsync(Key(userId));
        
        return new VerifyAuthenticatorOutput(true);
    }
    
    private string Key(string userId) => $"mfa:config:{userId}";
}