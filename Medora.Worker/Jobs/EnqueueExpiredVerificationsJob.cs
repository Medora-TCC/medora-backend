using System.Diagnostics;
using System.Text.Json;
using Medora.Application.Interfaces.Services;
using Medora.Application.Messages;
using Medora.Application.UseCases.EnqueueExpiredVerificationUseCase;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Quartz;

namespace Medora.Worker.Jobs;

[DisallowConcurrentExecution]
public class EnqueueExpiredVerificationsJob(
    EnqueueExpiredVerificationUseCase useCase,
    IWorkerEventLogger eventLogger,
    ILogger<EnqueueExpiredVerificationsJob> logger
    ) : IJob
{
    private const string JobKey = "[Job][EnqueueExpiredVerificationsJob]";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        // A execução manual (botão do admin) chega com Force no JobDataMap; o agendamento não manda nada.
        var data = context.MergedJobDataMap;
        var force = data.TryGetValue(WorkerJobs.ForceKey, out var forceValue) && forceValue is true;
        var correlationId = data.TryGetValue(WorkerJobs.CorrelationIdKey, out var id) ? id as string : null;

        logger.LogInformation("{JobKey} Iniciando job (manual: {Force})", JobKey, force);
        var sw = Stopwatch.StartNew();

        try
        {
            var total = await useCase.ExecuteAsync(force, cancellationToken);

            // Só a execução manual vai para o log do worker: o admin vê o resultado do clique
            // sem a tabela ganhar uma linha por hora.
            if (force)
                await WriteEventAsync(WorkerEventType.JobCompleted, "Information", correlationId, sw,
                    properties: JsonSerializer.Serialize(new { Enqueued = total }));
        }
        catch (Exception e)
        {
            logger.LogError(e, "{JobKey} Falha no job", JobKey);

            if (force)
                await WriteEventAsync(WorkerEventType.JobFailed, "Error", correlationId, sw, e);

            throw new JobExecutionException("Falha no Job") { RefireImmediately = false };
        }

        logger.LogInformation("{JobKey} Job finalizado", JobKey);
    }

    private Task WriteEventAsync(WorkerEventType type, string level, string? correlationId, Stopwatch sw,
        Exception? ex = null, string? properties = null) =>
        eventLogger.WriteAsync(
            WorkerEventLog.Create(nameof(EnqueueExpiredVerificationsJob), type, level,
                correlationId: correlationId, durationMs: sw.ElapsedMilliseconds, exception: ex, properties: properties),
            CancellationToken.None);
}
