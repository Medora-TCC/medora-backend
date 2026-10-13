using System.Security.Cryptography;
using Medora.Application.Common.Extensions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Domain.Enums;

namespace Medora.Application.ApplicationServices;

public class EmailDispatcherService(IRedisService redisService, IMessageBus messageBus) : IEmailDispatcherService
{
    public async Task SendVerificationEmailAsync(string userId, string email, MfaAction action)
    {
        var secureNumber = RandomNumberGenerator.GetInt32(0, 999999);
        
        var code = secureNumber.ToString().PadLeft(6, '0');
        
        await redisService.SetAsync($"{action.ToValue()}:{userId}", code, TimeSpan.FromMinutes(15), CacheCondition.Always);

        await messageBus.PublishAsync("email_queue",
            new SendEmailMessage(email, "Código de verificação - Medora", "EmailVerificationCode",
                new Dictionary<string, string>
                {
                    ["action_type"] = action.ToValue(),
                    ["verification_code"] = code,
                    ["email"] = email,
                    ["expiration_time_minutes"] = "15"
                }));
    }

    public async Task SendNewLoginEmailAlert(string userEmail, string deviceInfo, string ipAddress)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
        var now = localNow.DateTime;

        await messageBus.PublishAsync("email_queue",
            new SendEmailMessage(userEmail, "Novo Login - Medora", "NewLoginAlert",
                new Dictionary<string, string>
                {
                    ["user_email"] =  userEmail,
                    ["device_info"] = deviceInfo,
                    ["login_time"] =  now.ToString("dd/MM/yyyy HH:mm:ss"),
                    ["ip_address"] = ipAddress
                })
            );
    }
}