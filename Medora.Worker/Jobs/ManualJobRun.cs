using System.Diagnostics;
using System.Text.Json;
using Medora.Application.Interfaces.Services;
using Medora.Application.Messages;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Quartz;

namespace Medora.Worker.Jobs;

/// <summary>
/// Dados de uma execução de job disparada pelo admin (JobTriggerWorker). O agendamento não manda nada
/// no JobDataMap, então <see cref="Force"/> fica falso e nada é gravado no log do worker.
/// </summary>
public sealed class ManualJobRun
{
    private readonly string _source;
    private readonly IWorkerEventLogger _eventLogger;
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();

    private ManualJobRun(string source, IWorkerEventLogger eventLogger, bool force, string? correlationId)
    {
        _source = source;
        _eventLogger = eventLogger;
        Force = force;
        CorrelationId = correlationId;
    }

    public bool Force { get; }

    public string? CorrelationId { get; }

    public static ManualJobRun From(IJobExecutionContext context, string source, IWorkerEventLogger eventLogger)
    {
        var data = context.MergedJobDataMap;
        var force = data.TryGetValue(WorkerJobs.ForceKey, out var forceValue) && forceValue is true;
        var correlationId = data.TryGetValue(WorkerJobs.CorrelationIdKey, out var id) ? id as string : null;

        return new ManualJobRun(source, eventLogger, force, correlationId);
    }

    // Só a execução manual vai para o log do worker: o admin vê o resultado do clique
    // sem a tabela ganhar uma linha por execução agendada.
    public Task CompletedAsync(int enqueued) =>
        Force
            ? WriteAsync(WorkerEventType.JobCompleted, "Information",
                properties: JsonSerializer.Serialize(new { Enqueued = enqueued }))
            : Task.CompletedTask;

    public Task FailedAsync(Exception ex) =>
        Force ? WriteAsync(WorkerEventType.JobFailed, "Error", ex) : Task.CompletedTask;

    private Task WriteAsync(WorkerEventType type, string level, Exception? ex = null, string? properties = null) =>
        _eventLogger.WriteAsync(
            WorkerEventLog.Create(_source, type, level, correlationId: CorrelationId,
                durationMs: _stopwatch.ElapsedMilliseconds, exception: ex, properties: properties),
            CancellationToken.None);
}
