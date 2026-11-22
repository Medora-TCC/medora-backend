using Medora.Application.Dtos.Storage;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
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
    IMedicalRecordQueries medicalRecordQueries,
    IEmailDispatcherService emailDispatcher,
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

        // só quem acabou de selar chega aqui (já assinada volta lá em cima), então o email sai uma vez
        if (signature.PrescriptionId is { } prescriptionId)
            await NotifyPatientAsync(prescriptionId, signature.BucketName, signedKey);

        return true;
    }

    /// <summary>Manda a receita assinada ao paciente. Falha no email não desfaz a assinatura.</summary>
    private async Task NotifyPatientAsync(long prescriptionId, string bucketName, string signedKey)
    {
        try
        {
            var recipient = await medicalRecordQueries.GetPrescriptionEmailRecipient(prescriptionId);

            if (recipient is null)
            {
                logger.LogWarning("Receita {PrescriptionId} assinada sem paciente para avisar; email não enviado.", prescriptionId);
                return;
            }

            await emailDispatcher.SendPrescriptionSignedAsync(recipient, bucketName, signedKey);

            logger.LogInformation("Email da receita {PublicId} enfileirado para o paciente.", recipient.PublicId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Falha ao enfileirar o email da receita {PrescriptionId}.", prescriptionId);
        }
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
