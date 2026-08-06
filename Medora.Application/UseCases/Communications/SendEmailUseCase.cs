using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;

namespace Medora.Application.UseCases.Communications;

public class SendEmailUseCase(IEmailService emailService)
{
    public async Task SendEmail(SendEmailMessage message)
    {
        await emailService.SendEmailAsync(message);
    }
}