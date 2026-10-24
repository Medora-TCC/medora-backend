using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Prescriptions.GetPdf;

public class GetPrescriptionPdfUseCase(
    CurrentDoctorHelper currentDoctor,
    IPrescriptionRepository prescriptions,
    IDocumentSignatureRepository signatures,
    IFileStorageService storage)
{
    private const int UrlLifetimeMinutes = 5;

    public async Task<GetPrescriptionPdfOutput> Execute(GetPrescriptionPdfInput input, CancellationToken cancellationToken = default)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var prescription = await prescriptions.GetByPublicIdAsync(input.PublicId, cancellationToken);

        if (prescription is null || prescription.DoctorId != doctorId)
            throw new NotFoundException("Receita não encontrada.");

        var signature = await signatures.GetByPrescriptionIdAsync(prescription.Id, cancellationToken)
            ?? throw new NotFoundException("Receita não encontrada.");

        var objectKey = signature.Status == SignatureStatus.Signed && signature.SignedObjectKey is not null
            ? signature.SignedObjectKey
            : signature.UnsignedObjectKey;

        if (string.IsNullOrEmpty(objectKey))
            return new GetPrescriptionPdfOutput(signature.Status, null, null);

        var url = await storage.GetDownloadUrlAsync(signature.BucketName, objectKey, UrlLifetimeMinutes);

        return new GetPrescriptionPdfOutput(signature.Status, url.DownloadUrl, url.ExpiresAt);
    }
}
