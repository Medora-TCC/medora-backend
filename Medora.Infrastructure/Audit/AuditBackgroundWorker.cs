using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Audit;

public class AuditBackgroundWorker(
    AuditQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<AuditBackgroundWorker> logger) : BackgroundService
{
    private const int BatchSize = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (await queue.Reader.WaitToReadAsync(stoppingToken))
                await WriteBatchAsync(CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // a aplicação está desligando: segue pro esvaziamento abaixo
        }

        while (queue.Reader.TryPeek(out _))
            await WriteBatchAsync(CancellationToken.None);
    }

    private async Task WriteBatchAsync(CancellationToken cancellationToken)
    {
        var batch = new List<AuditEntry>(BatchSize);
        while (batch.Count < BatchSize && queue.Reader.TryRead(out var entry))
            batch.Add(entry);

        if (batch.Count == 0)
            return;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            db.AuditEntries.AddRange(batch);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex,
                "Falha ao gravar {Count} registros de auditoria. Primeiro: {Process} em {OccurredAt}",
                batch.Count, batch[0].Process, batch[0].OccurredAtUtc);
        }
    }
}
