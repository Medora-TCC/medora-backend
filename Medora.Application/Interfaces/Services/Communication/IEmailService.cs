using Medora.Application.Messages;

namespace Medora.Application.Interfaces.Services.Communication;

public interface IEmailService
{
    Task<bool> SendEmailAsync(SendEmailMessage message);
}