using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Medora.Infrastructure.Audit;

public class AuditRetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AuditRetentionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private static readonly TimeSpan WorkerLogsRetention = TimeSpan.FromDays(90);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await PurgeAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falha na rotina de retenção da auditoria.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task PurgeAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SET LOCAL medora.audit_retention = 'on'", cancellationToken);

        var deletedByRule = new Dictionary<string, int>();
        var knownProcesses = AuditRetentionPolicy.Rules().Where(r => r.Process is not null).Select(r => r.Process!).ToList();

        foreach (var (process, retention) in AuditRetentionPolicy.Rules())
        {
            var cutoff = now - retention;

            var deleted = process is null
                ? await db.AuditEntries
                    .Where(a => a.OccurredAtUtc < cutoff && (a.Process == null || !knownProcesses.Contains(a.Process)))
                    .ExecuteDeleteAsync(cancellationToken)
                : await db.AuditEntries
                    .Where(a => a.OccurredAtUtc < cutoff && a.Process == process)
                    .ExecuteDeleteAsync(cancellationToken);

            if (deleted > 0)
                deletedByRule[process ?? "General"] = deleted;
        }

        var workerLogsCutoff = timeProvider.GetUtcNow() - WorkerLogsRetention;

        var deletedWorkerLogs = await db.WorkerEventLogs
    .Where(w => w.CreatedAt < workerLogsCutoff)
    .ExecuteDeleteAsync(cancellationToken);

        if (deletedWorkerLogs > 0)
            deletedByRule["WorkerEventLogs"] = deletedWorkerLogs;

        if (deletedByRule.Count > 0)
        {
            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = now,
                Process = AuditProcesses.AuditRetentionPurge,
                Result = AuditResult.Success,
                MetadataJson = JsonSerializer.Serialize(new { deleted = deletedByRule }),
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
