using System.Security.Cryptography;
using Medora.Application.Dtos.Signatures;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Signatures.SubmitSignature;

/// <summary>
/// Pega uma mensagem da fila e manda o PDF para o Documenso assinar.
///
/// Antes de mandar, relê o estado no banco e confere se o arquivo continua sendo o
/// mesmo que foi guardado (a mensagem pode ter ficado na fila por um tempo).
/// </summary>
public class SubmitSignatureUseCase(
    IDocumentSignatureRepository signatures,
    ISignatureProvider provider,
    IFileStorageService storage,
    IUnitOfWork unitOfWork,
    ILogger<SubmitSignatureUseCase> logger)
{
    public async Task Execute(long documentSignatureId, CancellationToken cancellationToken = default)
    {
        var signature = await signatures.GetByIdAsync(documentSignatureId, cancellationToken);

        if (signature is null)
        {
            logger.LogWarning("Assinatura {Id} não encontrada; mensagem descartada.", documentSignatureId);
            return;
        }

        if (signature.Status != SignatureStatus.Pending)
        {
            logger.LogInformation(
                "Assinatura {Id} está em {Status}; nada a submeter.", signature.Id, signature.Status);
            return;
        }

        if (signature.ExternalEnvelopeId is not null)
        {
            logger.LogInformation(
                "Assinatura {Id} já tem o envelope {EnvelopeId} e não será ressubmetida; " +
                "o desfecho é decidido pela coleta.", signature.Id, signature.ExternalEnvelopeId);
            return;
        }

        var pdf = await storage.DownloadFileAsync(signature.BucketName, signature.UnsignedObjectKey);
        var hash = Convert.ToHexStringLower(SHA256.HashData(pdf));

        if (hash != signature.UnsignedHash)
        {
            throw new InvalidOperationException(
                $"O PDF armazenado da assinatura {signature.Id} não corresponde ao resumo congelado. " +
                $"Esperado {signature.UnsignedHash}, encontrado {hash}.");
        }

        try
        {
            var submission = await provider.SubmitAsync(new SignatureRequest(
                IdempotencyKey: signature.IdempotencyKey,
                FileName: $"{DocumentCategorySlug.For(signature.DocumentKind)}-{signature.Id}.pdf",
                UnsignedPdf: pdf,
                UnsignedHash: signature.UnsignedHash,
                Signer: BuildRequestedSigner()),
                cancellationToken);

            signature.MarkSubmitted(submission.ExternalId);

            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            signature.RegisterFailure(exception.Message);

            try
            {
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch (Exception persistException)
            {
                logger.LogError(persistException,
                    "Falha ao registrar a tentativa malsucedida da assinatura {Id}; " +
                    "a contagem de tentativas não avançou.", signature.Id);
            }

            logger.LogError(exception,
                "Falha ao submeter a assinatura {Id}; tentativa {Attempt} de {Max}.",
                signature.Id, signature.AttemptCount, DocumentSignature.MaxAttempts);

            throw;
        }

        logger.LogInformation(
            "Assinatura {Id} submetida sob o envelope {EnvelopeId}.",
            signature.Id, signature.ExternalEnvelopeId);
    }

    private static RequestedSigner BuildRequestedSigner() =>
        new(DisplayName: "Medora Assinatura Institucional",
            Email: string.Empty,
            Cpf: null,
            CouncilNumber: null,
            CouncilState: null);
}
