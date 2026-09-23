using Medora.Application.Dtos.Storage;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Signatures.CollectSignature;

/// <summary>
/// Baixa do Documenso o PDF já assinado e o registra no Medora.
///
/// Três coisas diferentes disparam isto: o webhook do Documenso, a varredura periódica do
/// worker e o reprocesso manual. 
/// </summary>
public class CollectSignatureUseCase(
    IDocumentSignatureRepository signatures,
    ISignatureProvider provider,
    IFileStorageService storage,
    IUnitOfWork unitOfWork,
    ILogger<CollectSignatureUseCase> logger)
{
    /// <returns><c>true</c> quando o documento está assinado e registrado.</returns>
    public async Task<bool> Execute(long documentSignatureId, CancellationToken cancellationToken = default)
    {
        var signature = await signatures.GetByIdAsync(documentSignatureId, cancellationToken);

        if (signature is null)
            return false;

        if (signature.Status == SignatureStatus.Signed)
            return true;

        if (signature.ExternalEnvelopeId is null ||
            signature.Status is not (SignatureStatus.Submitted
                                     or SignatureStatus.Pending
                                     or SignatureStatus.Failed))
            return false;

        var signed = await provider.TryRetrieveAsync(signature.ExternalEnvelopeId, cancellationToken);

        if (signed is null)
            return false;

        using var stream = new MemoryStream(signed.Content, writable: false);

        var signedKey = await storage.UploadFileAsync(new UploadFileInput(
            FileStream: stream,
            BucketName: signature.BucketName,
            OriginalFileName: $"assinado-{signature.Id}.pdf",
            ContentType: "application/pdf"));

        var frozenKey = signature.UnsignedObjectKey;

        async Task DiscardOrphanAsync(Exception cause)
        {
            try
            {
                await storage.DeleteFileAsync(signature.BucketName, signedKey);
            }
            catch (Exception discardException)
            {
                logger.LogWarning(discardException,
                    "Falha ao descartar o PDF assinado órfão em {Bucket}/{Key} da assinatura {Id} " +
                    "depois de {Causa}; requer limpeza manual no MinIO.",
                    signature.BucketName, signedKey, signature.Id, cause.GetType().Name);
            }
        }

        try
        {
            signature.MarkSigned(signedKey, signed.Hash, signed.Type, signed.SignedAt, signed.AssertedSignerAttributesJson);

            signature.ClearUnsignedObject();

            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (ConcurrentUpdateException exception)
        {
            await DiscardOrphanAsync(exception);

            logger.LogInformation(
                "Assinatura {Id} já havia sido coletada por outro processo; " +
                "a cópia concorrente do PDF assinado em {Bucket}/{Key} foi descartada.",
                signature.Id, signature.BucketName, signedKey);

            return false;
        }
        catch (Exception exception)
        {
            await DiscardOrphanAsync(exception);

            throw;
        }

        try
        {
            await storage.DeleteFileAsync(signature.BucketName, frozenKey);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception,
                "Falha ao apagar o PDF congelado em {Bucket}/{Key} da assinatura {Id} " +
                "depois da selagem; requer limpeza manual no MinIO.",
                signature.BucketName, frozenKey, signature.Id);
        }

        logger.LogInformation("Assinatura {Id} selada. Resumo do assinado: {Hash}.", signature.Id, signed.Hash);

        return true;
    }

    public async Task<bool> ExecuteByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        var signature = await signatures.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);

        if (signature is null)
        {
            logger.LogWarning("Nenhuma assinatura corresponde à chave {IdempotencyKey}.", idempotencyKey);
            return false;
        }

        return await Execute(signature.Id, cancellationToken);
    }
}
