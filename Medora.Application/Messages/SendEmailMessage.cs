namespace Medora.Application.Messages;

public record SendEmailMessage(
    string To,
    string Subject,
    string TemplateName,
    Dictionary<string, string> Parameters,
    // anexos vão por referência ao MinIO, não em bytes: a mensagem passa pelo RabbitMQ
    IReadOnlyList<EmailAttachment>? Attachments = null
    );

/// <summary>Arquivo do MinIO que o worker de email baixa e anexa na hora do envio.</summary>
public record EmailAttachment(string BucketName, string ObjectKey, string FileName, string ContentType);
