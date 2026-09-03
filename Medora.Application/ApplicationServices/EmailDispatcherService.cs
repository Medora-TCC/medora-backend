using System.Security.Cryptography;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Domain.Enums;

namespace Medora.Application.ApplicationServices;

public class EmailDispatcherService(IRedisService redisService, IMessageBus messageBus) : IEmailDispatcherService
{
    public async Task SendVerificationEmailAsync(string userId, string email, string type)
    {
        var secureNumber = RandomNumberGenerator.GetInt32(0, 999999);
        
        var code = secureNumber.ToString().PadLeft(6, '0');
        
        await redisService.SetAsync($"mfa:{userId}", code, TimeSpan.FromMinutes(15), CacheCondition.Always);

        await messageBus.PublishAsync("email_queue",
            new SendEmailMessage(email, "Código de verificação - Medora", "EmailVerificationCode",
                new Dictionary<string, string>
                {
                    ["action_type"] = type,
                    ["verification_code"] = code,
                    ["email"] = email,
                    ["expiration_time_minutes"] = "15",
                    ["support_email"] = "suporte@medora.com.br"
                }));
    }
}