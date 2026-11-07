using FluentValidation;
using Medora.Application.ApplicationServices;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.MedicalRecords.Finalize;

public class FinalizeMedicalRecordUseCase(
    IMedicalRecordRepository records,
    IDocumentSignatureRepository signatures,
    ClinicalPdfRenderService pdfRenderer,
    ClinicalDocumentFreezer freezer,
    IUnitOfWork unitOfWork,
    ILogger<FinalizeMedicalRecordUseCase> logger)
{
    private const string MedicalRecordUniqueIndexName = "IX_DocumentSignatures_MedicalRecordId";

    public async Task<FinalizeMedicalRecordOutput> Execute(
        FinalizeMedicalRecordInput input, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(input.Mode))
            throw new ValidationException("O modo de assinatura é inválido.");

        var record = await records.GetForFinalizationAsync(input.MedicalRecordId, cancellationToken)
            ?? throw new NotFoundException("Prontuário não encontrado.");

        if (record.Doctor.Person.UserId != input.ActingUserId)
            throw new NotFoundException("Prontuário não encontrado.");

        if (record.IsFinalized)
            throw new ConflictException("O prontuário já foi finalizado.");

        if (string.IsNullOrWhiteSpace(record.ContentJson))
            throw new ConflictException("O prontuário está vazio.");

        var pdf = pdfRenderer.RenderMedicalRecord(record, DateTimeOffset.UtcNow);

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        DocumentSignature? signature = null;

        try
        {
            record.FinalizeRecord();

            signature = await freezer.FreezeAsync(
                pdf,
                $"prontuario-{record.Id}.pdf",
                (bucket, key, hash) => DocumentSignature.ForMedicalRecord(record.Id, bucket, key, hash, input.Mode),
                cancellationToken);

            await signatures.AddAsync(signature, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync(cancellationToken);

            if (signature is not null)
            {
                try
                {
                    await freezer.DiscardAsync(signature);
                }
                catch (Exception discardException)
                {
                    logger.LogWarning(discardException,
                        "Falha ao descartar o PDF órfão em {Bucket}/{Key} do prontuário {MedicalRecordId} " +
                        "depois de reverter a finalização; requer limpeza manual no MinIO.",
                        signature.BucketName, signature.UnsignedObjectKey, record.Id);
                }
            }

            if (ex is UniqueConstraintViolationException { ConstraintName: MedicalRecordUniqueIndexName })
                throw new ConflictException("O prontuário já foi finalizado.");

            throw;
        }

        // Manual fica em AwaitingDoctor: só entra na fila quando o médico autorizar.
        if (input.Mode == SigningMode.Automatic)
            await freezer.EnqueueAsync(signature.Id);

        logger.LogInformation(
            "Prontuário {MedicalRecordId} finalizado pelo usuário {UserId} (modo {Mode}); assinatura {SignatureId} em {Status}.",
            record.Id, input.ActingUserId, input.Mode, signature.Id, signature.Status);

        return new FinalizeMedicalRecordOutput(record.Id, signature.Id, signature.UnsignedHash, signature.Status);
    }
}
