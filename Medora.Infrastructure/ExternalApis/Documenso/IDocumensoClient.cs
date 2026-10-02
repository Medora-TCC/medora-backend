namespace Medora.Infrastructure.ExternalApis.Documenso;

public record DocumensoEnvelope(
    string Id,
    string Status,
    string? RecipientToken,
    long? FieldId,
    long? DocumentId,
    string? EnvelopeItemId)
{
    public bool IsCompleted => string.Equals(Status, "COMPLETED", StringComparison.OrdinalIgnoreCase);
}

public interface IDocumensoClient
{
    Task<string> CreateEnvelopeAsync(
        string fileName, byte[] pdf, string recipientName, string recipientEmail,
        string externalId, CancellationToken ct);

    Task DistributeEnvelopeAsync(string envelopeId, CancellationToken ct);

    Task SignFieldWithTokenAsync(string token, long fieldId, string value, CancellationToken ct);

    Task CompleteWithTokenAsync(string token, long documentId, CancellationToken ct);

    Task<DocumensoEnvelope> GetEnvelopeAsync(string envelopeId, CancellationToken ct);

    Task<byte[]> DownloadSignedAsync(string envelopeItemId, CancellationToken ct);
}
