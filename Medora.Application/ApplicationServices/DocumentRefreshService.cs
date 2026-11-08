using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.ApplicationServices;

/// <summary>
/// Regenera o PDF congelado de um documento que ainda não foi enviado à Documenso,
/// para que ele mostre a data da autorização (e, na receita, a validade renovada).
/// Não faz commit: quem chama controla a transação e apaga a chave antiga depois do commit.
/// </summary>
public class DocumentRefreshService(
    IMedicalRecordRepository records,
    IPrescriptionRepository prescriptions,
    ClinicalPdfRenderService pdfRenderer,
    ClinicalDocumentFreezer freezer,
    ILogger<DocumentRefreshService> logger)
{
    /// <summary>Sobe o PDF novo, troca a referência na assinatura e devolve a chave do PDF antigo.</summary>
    public async Task<string> RefreshAsync(DocumentSignature signature, CancellationToken cancellationToken)
    {
        if (!signature.CanReplaceFrozenDocument)
            throw new InvalidOperationException(
                $"O documento congelado da assinatura {signature.Id} não pode ser trocado no estado {signature.Status}.");

        var (pdf, fileName) = await RenderAsync(signature, DateTimeOffset.UtcNow, cancellationToken);

        var frozen = await freezer.UploadAsync(pdf, fileName, cancellationToken);

        // A assinatura guarda um único bucket; se a configuração mudou, a chave nova apontaria para o lugar errado.
        if (frozen.BucketName != signature.BucketName)
        {
            await DiscardQuietlyAsync(frozen.BucketName, frozen.ObjectKey, signature.Id);
            throw new InvalidOperationException(
                $"O bucket configurado ({frozen.BucketName}) difere do bucket da assinatura {signature.Id} ({signature.BucketName}).");
        }

        var previousKey = signature.UnsignedObjectKey;
        signature.ReplaceFrozenDocument(frozen.ObjectKey, frozen.Hash);

        return previousKey;
    }

    /// <summary>Apaga um PDF sem propagar erro: o objeto órfão só gera aviso para limpeza manual.</summary>
    public async Task DiscardQuietlyAsync(string bucketName, string objectKey, long signatureId)
    {
        try
        {
            await freezer.DeleteAsync(bucketName, objectKey);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception,
                "Falha ao apagar o PDF {Bucket}/{Key} da assinatura {SignatureId}; requer limpeza manual no MinIO.",
                bucketName, objectKey, signatureId);
        }
    }

    private async Task<(byte[] Pdf, string FileName)> RenderAsync(
        DocumentSignature signature, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (signature.PrescriptionId is { } prescriptionId)
        {
            var prescription = await prescriptions.GetByIdAsync(prescriptionId, cancellationToken)
                ?? throw new InvalidOperationException($"Receita {prescriptionId} da assinatura {signature.Id} não encontrada.");

            var prescriptionRecord = await LoadRecordAsync(prescription.MedicalRecordId, signature.Id, cancellationToken);

            prescription.RenewExpiration();

            return (pdfRenderer.RenderPrescription(prescription, prescriptionRecord, now),
                $"receita-{prescription.PublicId}.pdf");
        }

        var medicalRecordId = signature.MedicalRecordId
            ?? throw new InvalidOperationException($"A assinatura {signature.Id} não está vinculada a nenhum documento clínico.");

        var record = await LoadRecordAsync(medicalRecordId, signature.Id, cancellationToken);

        return (pdfRenderer.RenderMedicalRecord(record, now), $"prontuario-{record.Id}.pdf");
    }

    private async Task<MedicalRecord> LoadRecordAsync(long medicalRecordId, long signatureId, CancellationToken cancellationToken) =>
        await records.GetForFinalizationAsync(medicalRecordId, cancellationToken)
        ?? throw new InvalidOperationException($"Prontuário {medicalRecordId} da assinatura {signatureId} não encontrado.");
}
