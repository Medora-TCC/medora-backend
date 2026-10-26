using FluentValidation;
using Medora.Application.ApplicationServices;
using Medora.Application.Dtos.Documents;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Documents;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Prescriptions.Issue;

public class IssuePrescriptionUseCase(
    IValidator<IssuePrescriptionInput> validator,
    IMedicalRecordRepository records,
    IPrescriptionRepository prescriptions,
    IDocumentSignatureRepository signatures,
    IClinicalPdfGenerator pdfGenerator,
    ISecretCodeGenerator secretCodes,
    ClinicalDocumentFreezer freezer,
    IUnitOfWork unitOfWork,
    IConfiguration configuration,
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

        var registration = record.Doctor.ProfessionalRegistration.OrderBy(pr => pr.Id).FirstOrDefault()
            ?? throw new ConflictException("O médico não possui registro profissional cadastrado; a receita não pode ser emitida.");

        var rqe = record.Doctor.RqeDoctors.OrderBy(r => r.Id).FirstOrDefault();

        var prescription = new Prescription
        {
            MedicalRecordId = record.Id,
            PatientId = record.PatientId,
            DoctorId = record.DoctorId
        };

        var secretCode = secretCodes.Generate();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(input.ValidForDays);

        prescription.Freeze(input.ContentText, expiresAt, secretCode);

        var baseUrl = configuration["Signatures:PublicBaseUrl"]
            ?? throw new InvalidOperationException("Signatures:PublicBaseUrl não está configurado.");

        var verificationUrl = $"{baseUrl.TrimEnd('/')}/prescriptions/{prescription.PublicId}";

        var pdf = pdfGenerator.GeneratePrescription(new PrescriptionPdfInput(
            PatientName: record.Patient.Person.FullName,
            PatientCpf: record.Patient.Person.CPF ?? string.Empty,
            PatientBirthDate: record.Patient.Person.BirthDate,
            DoctorName: record.Doctor.Person.FullName,
            CouncilNumber: registration.CouncilNumber,
            CouncilState: registration.CouncilState,
            Rqe: rqe?.RqeCode,
            Specialty: rqe?.Specialty.Name,
            IssuedAt: DateTimeOffset.UtcNow,
            ExpiresAt: expiresAt,
            TimeZoneId: record.Appointment.TimeZoneId,
            ContentText: input.ContentText,
            DocumentPublicId: prescription.PublicId,
            QrTargetUrl: verificationUrl));

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        DocumentSignature? signature = null;

        try
        {
            await prescriptions.AddAsync(prescription, cancellationToken);

            signature = await freezer.FreezeAsync(
                pdf,
                $"receita-{prescription.PublicId}.pdf",
                (bucket, key, hash) => DocumentSignature.ForPrescription(prescription, bucket, key, hash),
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

        await freezer.EnqueueAsync(signature.Id);

        logger.LogInformation(
            "Receita {PublicId} emitida pelo usuário {UserId}; assinatura {SignatureId} pendente. " +
            "A receita não será entregue ao paciente antes da selagem.",
            prescription.PublicId, input.ActingUserId, signature.Id);

        return new IssuePrescriptionOutput(
            prescription.PublicId, secretCode, signature.Id, verificationUrl);
    }
}
