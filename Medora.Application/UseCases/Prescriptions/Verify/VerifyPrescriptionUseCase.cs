using System.Security.Cryptography;
using System.Text;
using Medora.Application.Dtos.Signatures;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Application.UseCases.Prescriptions.ItiValidator;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Prescriptions.Verify;

/// <summary>
/// A tela de verificação do próprio Medora: quem tem a receita confere quem assinou.
///
/// Tudo que sai daqui é lido de dentro do PDF assinado, nunca do banco. Como quem
/// assina é a plataforma e não o médico, o CPF vem vazio.
/// </summary>
public class VerifyPrescriptionUseCase(
    IPrescriptionRepository prescriptions,
    IDocumentSignatureRepository signatures,
    IFileStorageService storage,
    ISignedPdfInspector inspector,
    ILogger<VerifyPrescriptionUseCase> logger)
{
    public async Task<(ResolveOutcome Outcome, SignedPdfReport? Report)> Execute(
        Guid publicId, string? secretCode, CancellationToken cancellationToken = default)
    {
        // Mesmo 404/401 do endpoint do validador, pelo mesmo motivo: é o que o item 9.2.4
        // da especificação manda.
        var prescription = await prescriptions.GetByPublicIdAsync(publicId, cancellationToken);

        if (prescription is null)
        {
            logger.LogInformation(
                "Verificação da receita {PublicId}: não encontrada.", publicId);

            return (ResolveOutcome.NotFound, null);
        }

        if (!SecretMatches(prescription, secretCode))
        {
            logger.LogWarning(
                "Verificação da receita {PublicId}: código secreto incorreto.", publicId);

            return (ResolveOutcome.Unauthorized, null);
        }

        var signature = await signatures.GetByPrescriptionIdAsync(prescription.Id, cancellationToken);

        if (signature is null || signature.Status != SignatureStatus.Signed
                              || signature.SignedObjectKey is null)
        {
            logger.LogInformation(
                "Verificação da receita {PublicId}: consultada antes da selagem; " +
                "não há laudo a emitir.", publicId);

            return (ResolveOutcome.NotFound, null);
        }

        // Baixa o PDF assinado.
        var pdf = await storage.DownloadFileAsync(signature.BucketName, signature.SignedObjectKey);

        if (!MatchesRecordedHash(pdf, signature.SignedHash))
        {
            logger.LogError(
                "Verificação da receita {PublicId}: os bytes recuperados de {Bucket}/{Key} " +
                "não correspondem ao resumo registrado na coleta da assinatura. " +
                "Nenhum laudo é emitido.",
                publicId, signature.BucketName, signature.SignedObjectKey);

            return (ResolveOutcome.IntegrityMismatch, null);
        }

        logger.LogInformation(
            "Verificação da receita {PublicId}: laudo emitido sobre o PDF selado.", publicId);

        return (ResolveOutcome.Ok, inspector.Inspect(pdf));
    }

    private static bool MatchesRecordedHash(byte[] pdf, string? recordedHash) =>
        !string.IsNullOrWhiteSpace(recordedHash)
        && string.Equals(
            Convert.ToHexStringLower(SHA256.HashData(pdf)),
            recordedHash,
            StringComparison.OrdinalIgnoreCase);

    private static bool SecretMatches(Prescription prescription, string? provided)
    {
        if (string.IsNullOrWhiteSpace(provided))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(prescription.SecretCode),
            Encoding.UTF8.GetBytes(provided));
    }
}
