using Medora.Application.ApplicationServices;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Signatures.AuthorizeSignature;

/// <summary>
/// O médico autoriza a assinatura de um documento manual: o PDF é regenerado com a data
/// da autorização e só então o documento entra na fila da Documenso.
/// </summary>
public class AuthorizeSignatureUseCase(
    CurrentDoctorHelper currentDoctor,
    IDocumentSignatureRepository signatures,
    DocumentRefreshService refresher,
    ClinicalDocumentFreezer freezer,
    IUnitOfWork unitOfWork,
    ILogger<AuthorizeSignatureUseCase> logger)
{
    private const string NotAwaitingDoctorMessage = "O documento não está aguardando a sua assinatura.";

    public async Task<SignatureActionOutput> Execute(
        AuthorizeSignatureInput input, CancellationToken cancellationToken = default)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var signature = await signatures.GetForDoctorAsync(input.SignatureId, doctorId, cancellationToken)
            ?? throw new NotFoundException("Documento não encontrado.");

        if (signature.Status != SignatureStatus.AwaitingDoctor)
            throw new ConflictException(NotAwaitingDoctorMessage);

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        string? previousKey = null;

        try
        {
            previousKey = await refresher.RefreshAsync(signature, cancellationToken);
            signature.Authorize();
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);

            // Só existe PDF novo se o upload chegou a acontecer; o antigo continua válido.
            if (previousKey is not null)
                await refresher.DiscardQuietlyAsync(signature.BucketName, signature.UnsignedObjectKey, signature.Id);

            // Duplo clique: a outra transação já autorizou (xmin mudou).
            if (exception is ConcurrentUpdateException)
                throw new ConflictException(NotAwaitingDoctorMessage);

            throw;
        }

        await refresher.DiscardQuietlyAsync(signature.BucketName, previousKey, signature.Id);

        await EnqueueAsync(signature.Id);

        logger.LogInformation(
            "Assinatura {SignatureId} autorizada pelo usuário {UserId}; PDF regenerado e documento na fila.",
            signature.Id, input.UserId);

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
            // A autorização já foi gravada; a reconciliação reenfileira Pending sem envelope.
            logger.LogWarning(exception,
                "Falha ao enfileirar a assinatura {SignatureId} depois da autorização; a reconciliação vai reenfileirar.",
                signatureId);
        }
    }
}
