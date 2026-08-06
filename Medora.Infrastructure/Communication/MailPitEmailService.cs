using MailKit.Net.Smtp;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using MimeKit;

namespace Medora.Infrastructure.Communication;

public class MailPitEmailService : IEmailService
{
    private const string Host = "localhost";
    private const int Port = 10008;
    private const string Username = "";
    private const string Password = "";
    
    private async Task<bool> SendAsync(MimeMessage message)
    {
        using var smtp = new SmtpClient();
        
        await smtp.ConnectAsync(Host, Port, false);
        await smtp.AuthenticateAsync(Username, Password);
            
        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
        
        return true;
    }

    public async Task<bool> SendEmailAsync(SendEmailMessage message)
    {
        throw new NotImplementedException();
    }
}