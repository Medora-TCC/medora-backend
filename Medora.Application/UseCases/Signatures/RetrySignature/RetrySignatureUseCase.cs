using Medora.Application.ApplicationServices;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Signatures.RetrySignature;

/// <summary>
/// Tentar de novo um documento em Failed. Sem envelope, o PDF é regenerado e volta para a fila.
/// Com envelope, o PDF e o envelope são mantidos: só zera as tentativas e reinicia o relógio,
/// e a reconciliação volta a coletar o envelope.
/// </summary>
public class RetrySignatureUseCase(
    CurrentDoctorHelper currentDoctor,
    IDocumentSignatureRepository signatures,
    DocumentRefreshService refresher,
    ClinicalDocumentFreezer freezer,
    IUnitOfWork unitOfWork,
    ILogger<RetrySignatureUseCase> logger)
{
    private const string NotFailedMessage = "O documento não está com falha.";

    public async Task<SignatureActionOutput> Execute(
        RetrySignatureInput input, CancellationToken cancellationToken = default)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var signature = await signatures.GetForDoctorAsync(input.SignatureId, doctorId, cancellationToken)
            ?? throw new NotFoundException("Documento não encontrado.");

        if (signature.Status != SignatureStatus.Failed)
            throw new ConflictException(NotFailedMessage);

        var regenerate = signature.CanReplaceFrozenDocument;

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        string? previousKey = null;

        try
        {
            if (regenerate)
                previousKey = await refresher.RefreshAsync(signature, cancellationToken);

            signature.Reopen();
            signature.MarkQueued();
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);

            if (previousKey is not null)
                await refresher.DiscardQuietlyAsync(signature.BucketName, signature.UnsignedObjectKey, signature.Id);

            if (exception is ConcurrentUpdateException)
                throw new ConflictException(NotFailedMessage);

            throw;
        }

        if (previousKey is not null)
            await refresher.DiscardQuietlyAsync(signature.BucketName, previousKey, signature.Id);

        if (signature.ExternalEnvelopeId is null)
            await EnqueueAsync(signature.Id);

        logger.LogInformation(
            "Assinatura {SignatureId} reaberta pelo usuário {UserId} (PDF regenerado: {Regenerated}).",
            signature.Id, input.UserId, regenerate);

        return new SignatureActionOutput(signature.Id, signature.Status);
    }

    private async Task EnqueueAsync(long signatureId)
    {
        try
        {
            await freezer.EnqueueAsync(signatureId);
        }
        catch (Exception exception)
        {
            // A reabertura já foi gravada; a reconciliação reenfileira Pending sem envelope.
            logger.LogWarning(exception,
                "Falha ao enfileirar a assinatura {SignatureId} depois de tentar de novo; a reconciliação vai reenfileirar.",
                signatureId);
        }
    }
}
