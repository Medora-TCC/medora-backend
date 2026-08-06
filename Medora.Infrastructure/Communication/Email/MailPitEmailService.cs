using MailKit.Net.Smtp;
using MailKit.Security;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using MimeKit;
using Scriban;

namespace Medora.Infrastructure.Communication.Email;

public class MailPitEmailService : IEmailService
{
    private const string Host = "localhost";
    private const int Port = 10008;
    private const string Username = "";
    private const string Password = "";

    public async Task<bool> SendEmailAsync(SendEmailMessage data)
    {
        var templatePath = Path.Combine(Directory.GetCurrentDirectory(), "Templates", $"{data.TemplateName}.html");

        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"Template {data.TemplateName} não encontrado.");

        var templateContent = await File.ReadAllTextAsync(templatePath);
        var template = Template.Parse(templateContent);
        var htmlBody = await template.RenderAsync(data.Parameters);

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Medora", "noreply@medora.com"));
        message.To.Add(new MailboxAddress("", data.To));
        message.Subject = data.Subject;

        var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
        message.Body = bodyBuilder.ToMessageBody();

        await SendAsync(message);

        return true;
    }

    private async Task<bool> SendAsync(MimeMessage message)
    {
        using var smtp = new SmtpClient();

        await smtp.ConnectAsync(Host, Port, SecureSocketOptions.None);
        await smtp.AuthenticateAsync(Username, Password);

        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);

        return true;
    }
}