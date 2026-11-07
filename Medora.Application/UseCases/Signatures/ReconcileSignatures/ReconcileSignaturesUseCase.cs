using Medora.Application.ApplicationServices;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Signatures;
using Medora.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Signatures.ReconcileSignatures;

public record ReconciliationReport(int Requeued, int Collected, int Overdue, int Failed);

/// <summary>
/// A varredura periódica do worker. Existe pq nada no caminho normal é garantido:
/// a mensagem para a fila pode se perder, e o aviso do Documenso também.
///
/// Ela faz três coisas:
///
/// 1. O que ficou parado sem nunca chegar ao Documenso, ela manda de novo para a fila.
/// 2. O que já está no Documenso e ainda não foi baixado, ela tenta baixar.
/// 3. O que está parado há mais de 24 horas, ela registra no log para alguém olhar.
/// </summary>
public class ReconcileSignaturesUseCase(
    IDocumentSignatureRepository signatures,
    IScopedSignatureCollector collect,
    ClinicalDocumentFreezer freezer,
    ILogger<ReconcileSignaturesUseCase> logger)
{
    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan OverdueAfter = TimeSpan.FromHours(24);
    private static readonly TimeSpan AbandonedAfter = TimeSpan.FromDays(7);

    private const int RequeueBatchSize = 50;
    private const int CollectBatchSize = 50;
    private const int OverdueBatchSize = 100;

    public async Task<ReconciliationReport> Execute(CancellationToken cancellationToken = default)
    {
        var requeued = 0;
        var collected = 0;
        var failed = 0;

        var toRequeue = await signatures.ListPendingWithoutEnvelopeAsync(StaleAfter, RequeueBatchSize, cancellationToken);

        var toCollect = await signatures.ListAwaitingCollectionAsync(StaleAfter, AbandonedAfter, CollectBatchSize, cancellationToken);

        foreach (var signature in toRequeue)
        {
            try
            {
                await freezer.EnqueueAsync(signature.Id);
                requeued++;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                failed++;

                logger.LogError(exception,
                    "Falha ao reenfileirar a assinatura {Id} em {Status}; " +
                    "o ciclo segue para as demais.", signature.Id, signature.Status);
            }
        }

        foreach (var signature in toCollect)
        {
            try
            {
                if (await collect.CollectAsync(signature.Id, cancellationToken))
                    collected++;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                failed++;

                logger.LogError(exception,
                    "Falha ao coletar a assinatura {Id} em {Status}; " +
                    "o ciclo segue para as demais.", signature.Id, signature.Status);
            }
        }

        var overdue = await signatures.ListPendingLongerThanAsync(OverdueAfter, OverdueBatchSize, cancellationToken);

        var abandonedBefore = DateTimeOffset.UtcNow - AbandonedAfter;

        foreach (var signature in overdue)
        {
            if (signature.ExternalEnvelopeId is not null &&
                (signature.QueuedAt ?? signature.FrozenAt) is { } clockStart &&
                clockStart < abandonedBefore)
            {
                logger.LogWarning(
                    "Assinatura {Id} está com o envelope {Envelope} no provedor há mais de {Dias} dias " +
                    "sem conclusão, em {Status}; saiu do lote de coleta e NÃO é mais tentada " +
                    "automaticamente — exige intervenção humana no provedor. Último erro: {Error}",
                    signature.Id, signature.ExternalEnvelopeId, AbandonedAfter.TotalDays,
                    signature.Status, signature.LastError ?? "nenhum");

                continue;
            }

            if (signature.Status == SignatureStatus.Failed)
            {
                if (signature.ExternalEnvelopeId is not null)
                {
                    logger.LogWarning(
                        "Assinatura {Id} esgotou as {Attempts} tentativas de submissão, mas tem o envelope " +
                        "{Envelope} no provedor; não será reenfileirada e segue sendo coletada a cada ciclo. " +
                        "Último erro: {Error}",
                        signature.Id, signature.AttemptCount, signature.ExternalEnvelopeId,
                        signature.LastError ?? "nenhum");

                    continue;
                }

                logger.LogWarning(
                    "Assinatura {Id} esgotou as {Attempts} tentativas e está em Failed sem envelope no " +
                    "provedor; não será reenfileirada nem coletada e exige intervenção manual. " +
                    "Último erro: {Error}",
                    signature.Id, signature.AttemptCount, signature.LastError ?? "nenhum");

                continue;
            }

            logger.LogWarning(
                "Assinatura {Id} ainda em andamento há mais de 24 horas, em {Status}, " +
                "com {Attempts} tentativas. Último erro: {Error}",
                signature.Id, signature.Status, signature.AttemptCount, signature.LastError ?? "nenhum");
        }

        if (requeued > 0 || collected > 0 || failed > 0 || overdue.Count > 0)
        {
            logger.LogInformation(
                "Reconciliação: {Requeued} reenfileiradas, {Collected} coletadas, " +
                "{Failed} com erro, {Overdue} vencidas.",
                requeued, collected, failed, overdue.Count);
        }

        return new ReconciliationReport(requeued, collected, overdue.Count, failed);
    }
}
