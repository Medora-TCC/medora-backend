namespace Medora.Application.Messages;

public record SendEmailMessage(
    string To,
    string Subject,
    string TemplateName,
    Dictionary<string, string> Parameters
    );