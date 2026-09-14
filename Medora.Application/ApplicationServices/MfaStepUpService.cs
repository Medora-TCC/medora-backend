using System.Security.Cryptography;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Security;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;

namespace Medora.Application.ApplicationServices;

public class MfaStepUpService(
    IRedisService redisService,
    IHashService hashService
    ) : IMfaStepUpService
{
    public async Task<string> GenerateMfaStepUpTokenAsync(string userId, MfaAction action)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(32);
        var rawToken = Convert.ToHexString(randomBytes);

        var tokenHash = hashService.HashString(rawToken);
        var key = Key(userId, action.ToString(), tokenHash);
        
        await redisService.SetAsync(key, string.Empty,TimeSpan.FromMinutes(5));

        return $"{action}:{rawToken}";
    }

    public async Task<bool> VerifyMfaStepUpTokenAsync(string userId, string token, MfaAction action)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new MfaIncorrectTokenException();
        
        var info = token.Split(':');
        if (info.Length != 2)
            throw new MfaIncorrectTokenException();
        
        var requestAction = info[0];
        
        var rawToken = info[1];
        if(requestAction != action.ToString())
            throw new MfaIncorrectTokenException();
        
        var tokenHash = hashService.HashString(rawToken);
        var key = Key(userId, requestAction, tokenHash);
        
        var wasDeleted = await redisService.KeyDeleteAsync(key);
        
        return !wasDeleted ? throw new MfaIncorrectTokenException() : true;
    }
    
    private string Key(string userId, string action, string token) => $"mfa:stepup:{userId}:{action}:{token}";
}
