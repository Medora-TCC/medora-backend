using MailKit.Net.Smtp;
using MailKit.Security;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Application.Messages;
using MimeKit;
using Scriban;

namespace Medora.Infrastructure.Communication.Email;

public class MailPitEmailService(IFileStorageService storage) : IEmailService
{
    private const string Host = "localhost";
    private const int Port = 10008;

    public async Task<bool> SendEmailAsync(SendEmailMessage data)
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var templatePath = Path.Combine(baseDir, "Templates", $"{data.TemplateName}.html");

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

        foreach (var attachment in data.Attachments ?? [])
        {
            var content = await storage.DownloadFileAsync(attachment.BucketName, attachment.ObjectKey);
            bodyBuilder.Attachments.Add(attachment.FileName, content, ContentType.Parse(attachment.ContentType));
        }

        message.Body = bodyBuilder.ToMessageBody();

        await SendAsync(message);

        return true;
    }

    private async Task SendAsync(MimeMessage message)
    {
        using var smtp = new SmtpClient();

        await smtp.ConnectAsync(Host, Port, SecureSocketOptions.None);

        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }
}