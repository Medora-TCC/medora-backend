using System.Security.Cryptography;
using Medora.Application.Dtos.Storage;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Application.Messages;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.ApplicationServices;

public class ClinicalDocumentFreezer(
    IFileStorageService storage,
    IMessageBus bus,
    ILogger<ClinicalDocumentFreezer> logger,
    string bucketName)
{
    public async Task<DocumentSignature> FreezeAsync(
        byte[] pdf,
        string fileName,
        Func<string, string, string, DocumentSignature> factory,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var stream = new MemoryStream(pdf, writable: false);

        var objectKey = await storage.UploadFileAsync(new UploadFileInput(
            FileStream: stream,
            BucketName: bucketName,
            OriginalFileName: fileName,
            ContentType: "application/pdf"));

        var hash = Convert.ToHexStringLower(SHA256.HashData(pdf));

        logger.LogInformation(
            "Documento congelado em {Bucket}/{Key} com resumo {Hash}.", bucketName, objectKey, hash);

        return factory(bucketName, objectKey, hash);
    }

    public Task EnqueueAsync(long documentSignatureId) =>
        bus.PublishAsync(SignatureQueues.Sign, new SignDocumentMessage(documentSignatureId));

    public Task DiscardAsync(DocumentSignature signature) =>
        storage.DeleteFileAsync(signature.BucketName, signature.UnsignedObjectKey);
}
