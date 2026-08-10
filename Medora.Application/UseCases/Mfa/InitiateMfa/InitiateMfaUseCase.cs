using System.Security.Cryptography;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public class InitiateMfaUseCase(IMessageBus messageBus, IUserQueries userQueries, IRedisService redisService)
{
    public async Task<OutputInitiateMfa> InitiateMfa(string userId, string email)
    {
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {
            return new OutputInitiateMfa(true, null);
        }
        
        var secureNumber = RandomNumberGenerator.GetInt32(0, 999999);
        
        var code = secureNumber.ToString().PadLeft(6, '0');
        
        await redisService.SetAsync($"mfa:{userId}", code, TimeSpan.FromMinutes(15), CacheCondition.Always);

        await messageBus.PublishAsync("email_queue",
            new SendEmailMessage(email, "Código de verificação - Medora", "EmailVerificationCode",
                new Dictionary<string, string>
                {
                    ["action_type"] = "mfa",
                    ["user_first_name"] = "Teste",
                    ["verification_code"] = code,
                    ["expiration_time_minutes"] = "15",
                    ["support_email"] = "suporte@medora.com.br"
                }));

        return new OutputInitiateMfa(false, email);
    }
}