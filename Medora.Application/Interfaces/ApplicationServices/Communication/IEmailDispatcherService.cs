using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.ApplicationServices.Communication;

public interface IEmailDispatcherService
{
    Task SendVerificationEmailAsync(string userId, string email, MfaAction action);
    Task SendNewLoginEmailAlert(string userEmail, string? deviceInfo, string? ipAddress);
}