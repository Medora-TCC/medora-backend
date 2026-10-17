using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.MedicalRecords.GetPdf;

public class GetMedicalRecordPdfUseCase(IMedicalRecordRepository records, IDocumentSignatureRepository signatures, IFileStorageService storage)
{
    private const int UrlLifetimeMinutes = 5;

    public async Task<GetMedicalRecordPdfOutput> Execute(GetMedicalRecordPdfInput input, CancellationToken cancellationToken = default)
    {
        var record = await records.GetForFinalizationAsync(input.MedicalRecordId, cancellationToken);

        if (record is null || record.Doctor.Person.UserId != input.UserId)
            throw new NotFoundException("Prontuário não encontrado.");

        var signature = await signatures.GetByMedicalRecordIdAsync(record.Id, cancellationToken)
            ?? throw new NotFoundException("O prontuário ainda não foi finalizado.");

        var objectKey = signature.Status == SignatureStatus.Signed && signature.SignedObjectKey is not null
            ? signature.SignedObjectKey
            : signature.UnsignedObjectKey;

        if (string.IsNullOrEmpty(objectKey))
            throw new ConflictException("O PDF do prontuário não está disponível no momento.");

        var url = await storage.GetDownloadUrlAsync(signature.BucketName, objectKey, UrlLifetimeMinutes);

        return new GetMedicalRecordPdfOutput(signature.Status, url.DownloadUrl, url.ExpiresAt);
    }
}
