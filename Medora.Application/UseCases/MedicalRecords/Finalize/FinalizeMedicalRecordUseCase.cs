using Medora.Application.ApplicationServices;
using Medora.Application.Dtos.Documents;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Documents;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.MedicalRecords.Finalize;

public class FinalizeMedicalRecordUseCase(
    IMedicalRecordRepository records,
    IDocumentSignatureRepository signatures,
    IClinicalPdfGenerator pdfGenerator,
    ClinicalDocumentFreezer freezer,
    IUnitOfWork unitOfWork,
    ILogger<FinalizeMedicalRecordUseCase> logger)
{
    private const string MedicalRecordUniqueIndexName = "IX_DocumentSignatures_MedicalRecordId";

    public async Task<FinalizeMedicalRecordOutput> Execute(
        FinalizeMedicalRecordInput input, CancellationToken cancellationToken = default)
    {
        var record = await records.GetForFinalizationAsync(input.MedicalRecordId, cancellationToken)
            ?? throw new NotFoundException("Prontuário não encontrado.");

        if (record.Doctor.Person.UserId != input.ActingUserId)
            throw new NotFoundException("Prontuário não encontrado.");

        if (record.IsFinalized)
            throw new ConflictException("O prontuário já foi finalizado.");

        if (string.IsNullOrWhiteSpace(record.ContentJson))
            throw new ConflictException("O prontuário está vazio.");

        var registration = record.Doctor.ProfessionalRegistration.OrderBy(pr => pr.Id).FirstOrDefault()
            ?? throw new ConflictException("O médico não possui registro profissional cadastrado; o documento não pode ser emitido.");

        var rqe = record.Doctor.RqeDoctors.OrderBy(r => r.Id).FirstOrDefault();

        var pdf = pdfGenerator.GenerateMedicalRecord(new MedicalRecordPdfInput(
            PatientName: record.Patient.Person.FullName,
            PatientCpf: record.Patient.Person.CPF ?? string.Empty,
            PatientBirthDate: record.Patient.Person.BirthDate,
            DoctorName: record.Doctor.Person.FullName,
            CouncilNumber: registration.CouncilNumber,
            CouncilState: registration.CouncilState,
            Rqe: rqe?.RqeCode,
            Specialty: rqe?.Specialty.Name,
            AppointmentAt: record.Appointment.StartDateTime,
            AppointmentType: record.Appointment.Type,
            SignedAt: DateTimeOffset.UtcNow,
            TimeZoneId: record.Appointment.TimeZoneId,
            ContentJson: record.ContentJson,
            DocumentPublicId: Guid.NewGuid()));

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        DocumentSignature? signature = null;

        try
        {
            record.FinalizeRecord();

            signature = await freezer.FreezeAsync(
                pdf,
                $"prontuario-{record.Id}.pdf",
                (bucket, key, hash) => DocumentSignature.ForMedicalRecord(record.Id, bucket, key, hash),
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

        await freezer.EnqueueAsync(signature.Id);

        logger.LogInformation(
            "Prontuário {MedicalRecordId} finalizado pelo usuário {UserId}; assinatura {SignatureId} pendente.",
            record.Id, input.ActingUserId, signature.Id);

        return new FinalizeMedicalRecordOutput(record.Id, signature.Id, signature.UnsignedHash, signature.Status);
    }
}
