using System.Security.Cryptography;
using System.Text;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Prescriptions.ItiValidator;

/// <summary>
/// O paciente aponta a câmera no QR Code da receita. O aplicativo do validador do ITI
/// (órgão do governo) abre o link, e é aqui que ele chega.
///
/// A resposta é um link temporário para o PDF assinado (cinco minutos).
///
/// O que esta classe <b>não</b> faz: dizer se a assinatura é válida.
/// </summary>
public class ResolveSignedPrescriptionUseCase(
    IPrescriptionRepository prescriptions,
    IDocumentSignatureRepository signatures,
    IFileStorageService storage,
    ILogger<ResolveSignedPrescriptionUseCase> logger)
{
    private const int UrlLifetimeMinutes = 5;

    public async Task<ResolveSignedPrescriptionOutput> Execute(ResolveSignedPrescriptionInput input, CancellationToken cancellationToken = default)
    {
        // Responder 404 para receita inexistente e 401 para código errado é o que o item
        // 9.2.4 da especificação manda, e é por isso que tá assim. O efeito colateral
        // é que um 401 confirma que aquela receita existe.
        //
        // O registro abaixo anota o PublicId e o desfecho, NUNCA o código secreto: ele
        // vem na query string, que é o pedaço da URL que mais sobra em log de proxy.
        var prescription = await prescriptions.GetByPublicIdAsync(input.PublicId, cancellationToken);

        if (prescription is null)
        {
            logger.LogInformation("Consulta do validador para a receita {PublicId}: não encontrada.", input.PublicId);

            return new ResolveSignedPrescriptionOutput(ResolveOutcome.NotFound, null);
        }

        if (!SecretMatches(prescription, input.SecretCode))
        {
            logger.LogWarning(
                "Consulta do validador para a receita {PublicId}: código secreto incorreto.",
                input.PublicId);

            return new ResolveSignedPrescriptionOutput(ResolveOutcome.Unauthorized, null);
        }

        var signature = await signatures.GetByPrescriptionIdAsync(prescription.Id, cancellationToken);

        if (signature is null || signature.Status != SignatureStatus.Signed
                              || signature.SignedObjectKey is null)
        {
            logger.LogInformation(
                "Consulta do validador para a receita {PublicId}: consultada antes da selagem; " +
                "nada é entregue.", input.PublicId);

            return new ResolveSignedPrescriptionOutput(ResolveOutcome.NotFound, null);
        }

        var presigned = await storage.GetDownloadUrlAsync(
            signature.BucketName, signature.SignedObjectKey, UrlLifetimeMinutes);

        logger.LogInformation(
            "Consulta do validador para a receita {PublicId}: URL temporária emitida.",
            input.PublicId);

        return new ResolveSignedPrescriptionOutput(ResolveOutcome.Ok, presigned.DownloadUrl);
    }

    private static bool SecretMatches(Prescription prescription, string? provided)
    {
        if (string.IsNullOrWhiteSpace(provided))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(prescription.SecretCode),
            Encoding.UTF8.GetBytes(provided));
    }
}
