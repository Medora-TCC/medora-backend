using System.Security.Cryptography;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Mfa.ConfigureAuthenticator;

public class ConfigureAuthenticatorUseCase(
    IUserQueries userQueries,
    IOtpService otpService,
    IEncryptionService encryptionService,
    IRedisService redisService)
{
    public async Task<ConfigureAuthenticatorOutput> ConfigureAuthenticator(string userId)
    {
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
            throw new ConflictException("Usuário já possui um aplicativo autenticador ativo configurado.");

        var (base32Secret, rawBytes) = otpService.GenerateTotpSecretKey();

        var totpSecret = encryptionService.Encrypt(rawBytes);
        
        var userEmail = await userQueries.GetUserEmail(userId);

        await redisService.SetAsync(Key(userId, totpSecret), "", TimeSpan.FromMinutes(5));

        var totpUri = $"otpauth://totp/Medora:{userEmail}?secret={base32Secret}&issuer=Medora";

        return new ConfigureAuthenticatorOutput(totpUri);
    }

    private string Key(string userId, string totpSecret) => $"mfa:config:{userId}:{totpSecret}";
}