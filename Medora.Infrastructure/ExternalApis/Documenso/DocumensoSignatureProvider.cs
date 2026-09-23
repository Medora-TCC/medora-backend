using System.Security.Cryptography;
using System.Text.Json;
using Medora.Application.Dtos.Signatures;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Medora.Infrastructure.ExternalApis.Documenso;

public class DocumensoSignatureProvider(
    IDocumensoClient client,
    ISignedPdfInspector inspector,
    IOptions<DocumensoOptions> options,
    ILogger<DocumensoSignatureProvider> logger) : ISignatureProvider
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly DocumensoOptions _options = options.Value;

    public string Name => "documenso";

    public async Task<SignatureSubmission> SubmitAsync(SignatureRequest request, CancellationToken cancellationToken)
    {
        var envelopeId = await client.CreateEnvelopeAsync(
            request.FileName,
            request.UnsignedPdf,
            recipientName: "Medora Assinatura Institucional",
            recipientEmail: _options.ServiceAccountEmail,
            externalId: request.IdempotencyKey,
            cancellationToken);

        await client.DistributeEnvelopeAsync(envelopeId, cancellationToken);

        var envelope = await client.GetEnvelopeAsync(envelopeId, cancellationToken);

        if (envelope.RecipientToken is null || envelope.FieldId is null || envelope.DocumentId is null)
            throw new InvalidOperationException(
                $"O envelope {envelopeId} nao devolveu token, campo de assinatura ou documentId. " +
                "Sem os tres nao ha como concluir a assinatura pelo servidor.");

        await client.SignFieldWithTokenAsync(envelope.RecipientToken, envelope.FieldId.Value, "Medora", cancellationToken);

        await client.CompleteWithTokenAsync(envelope.RecipientToken, envelope.DocumentId.Value, cancellationToken);

        return new SignatureSubmission(envelopeId, IsComplete: false);
    }

    public async Task<SignedDocument?> TryRetrieveAsync(string externalId, CancellationToken cancellationToken)
    {
        var envelope = await client.GetEnvelopeAsync(externalId, cancellationToken);

        if (!envelope.IsCompleted)
            return null;

        if (envelope.EnvelopeItemId is null)
            throw new InvalidOperationException($"O envelope {externalId} está concluído mas não expôs o item para download.");

        var content = await client.DownloadSignedAsync(envelope.EnvelopeItemId, cancellationToken);
        var report = inspector.Inspect(content);

        if (!report.HasSignature)
            throw new InvalidOperationException($"O envelope {externalId} está concluído, mas o PDF baixado não contém assinatura.");

        return new SignedDocument(
            Content: content,
            Hash: Convert.ToHexStringLower(SHA256.HashData(content)),
            // a gente se declara avançado (e não qualificado), mas mantemos o mecanismo simulado da qualificada.
            Type: SignatureType.AdvancedElectronic,
            SignedAt: report.TimestampAt ?? DateTimeOffset.UtcNow,
            AssertedSignerAttributesJson: JsonSerializer.Serialize(new
            {
                subject = report.SignerSubject,
                issuer = report.IssuerSubject,
                chain = report.ChainSubjects,
                subFilter = report.SubFilter,
                cpf = report.Cpf,
                cnpj = report.Cnpj,
                councilNumber = report.CouncilNumber,
                councilState = report.CouncilState,
                rqe = report.Rqe,
                hasTimestamp = report.HasTimestamp,
                timestampAt = report.TimestampAt
            }, Json));
    }
}
