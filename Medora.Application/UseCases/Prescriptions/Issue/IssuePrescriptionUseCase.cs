using FluentValidation;
using Medora.Application.ApplicationServices;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Prescriptions.Issue;

public class IssuePrescriptionUseCase(
    IValidator<IssuePrescriptionInput> validator,
    IMedicalRecordRepository records,
    IPrescriptionRepository prescriptions,
    IDocumentSignatureRepository signatures,
    ClinicalPdfRenderService pdfRenderer,
    ISecretCodeGenerator secretCodes,
    ClinicalDocumentFreezer freezer,
    IUnitOfWork unitOfWork,
    ILogger<IssuePrescriptionUseCase> logger)
{
    public async Task<IssuePrescriptionOutput> Execute(
        IssuePrescriptionInput input, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        var record = await records.GetForFinalizationAsync(input.MedicalRecordId, cancellationToken)
            ?? throw new NotFoundException("Prontuário não encontrado.");

        if (record.Doctor.Person.UserId != input.ActingUserId)
            throw new NotFoundException("Prontuário não encontrado.");

        var prescription = new Prescription
        {
            MedicalRecordId = record.Id,
            PatientId = record.PatientId,
            DoctorId = record.DoctorId
        };

        var secretCode = secretCodes.Generate();

        prescription.Freeze(input.ContentText, input.ValidForDays, secretCode);

        var pdf = pdfRenderer.RenderPrescription(prescription, record, DateTimeOffset.UtcNow);
        var verificationUrl = pdfRenderer.VerificationUrl(prescription);

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        DocumentSignature? signature = null;

        try
        {
            await prescriptions.AddAsync(prescription, cancellationToken);

            signature = await freezer.FreezeAsync(
                pdf,
                $"receita-{prescription.PublicId}.pdf",
                (bucket, key, hash) => DocumentSignature.ForPrescription(prescription, bucket, key, hash, input.Mode),
                cancellationToken);

            await signatures.AddAsync(signature, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception)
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
                        "Falha ao descartar o PDF órfão em {Bucket}/{Key} da receita {PublicId} " +
                        "depois de reverter a emissão; requer limpeza manual no MinIO.",
                        signature.BucketName, signature.UnsignedObjectKey, prescription.PublicId);
                }
            }

            // Sem tradução de violação de unicidade aqui: diferente do prontuário, cada
            // Execute cria uma Prescription nova (identity próprio) e duas chamadas
            // concorrentes nunca disputam a mesma linha. Acontece pq múltiplas receitas por
            // prontuário são válidas (ex.: receita simples + receituário de controle
            // especial na mesma consulta).
            throw;
        }

        // Manual fica em AwaitingDoctor: só entra na fila quando o médico autorizar.
        if (input.Mode == SigningMode.Automatic)
            await freezer.EnqueueAsync(signature.Id);

        logger.LogInformation(
            "Receita {PublicId} emitida pelo usuário {UserId} (modo {Mode}); assinatura {SignatureId} em {Status}. " +
            "A receita não será entregue ao paciente antes da selagem.",
            prescription.PublicId, input.ActingUserId, input.Mode, signature.Id, signature.Status);

        return new IssuePrescriptionOutput(
            prescription.PublicId, secretCode, signature.Id, verificationUrl);
    }
}
