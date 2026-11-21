using System.Text.Json;
using Medora.Application.Interfaces.Services;
using Medora.Application.Messages;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Extensions;
using Quartz;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker.Workers;

/// <summary>
/// Consome os pedidos de execução manual feitos pelo admin e dispara o job correspondente no Quartz.
/// O job em si roda como no agendamento (inclusive respeitando o DisallowConcurrentExecution).
/// </summary>
public class JobTriggerWorker(
    ILogger<JobTriggerWorker> logger,
    IServiceProvider serviceProvider,
    IConnection connection,
    ISchedulerFactory schedulerFactory
) : BackgroundService
{
    private const string WorkerKey = "[Worker][JobTrigger]";
    private const string SourceName = nameof(JobTriggerWorker);

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("{WorkerKey} Iniciado", WorkerKey);

        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, ea) => HandleMessageAsync(channel, ea, cancellationToken);

        await channel.BasicConsumeAsync(
            queue: QueueNames.JobTrigger,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("{WorkerKey} Finalizando", WorkerKey);
        }
    }

    private async Task HandleMessageAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        TriggerJobMessage? message = null;

        try
        {
            message = JsonSerializer.Deserialize<TriggerJobMessage>(ea.Body.Span);

            if (message is null || !WorkerJobs.All.Contains(message.JobName))
            {
                logger.LogWarning("{WorkerKey} Pedido inválido (job {JobName}). Enviando para DLQ",
                    WorkerKey, message?.JobName);
                await AuditAsync(WorkerEventType.InvalidPayload, "Warning", message, ea.DeliveryTag);
                await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
                return;
            }

            // Grava antes de disparar: o job roda em outra thread e pode terminar (e gravar o JobCompleted)
            // antes de TriggerJob voltar, o que deixaria o log fora de ordem.
            logger.LogInformation("{WorkerKey} Disparando job {JobName} a pedido de {RequestedBy}",
                WorkerKey, message.JobName, message.RequestedBy);
            await AuditAsync(WorkerEventType.JobTriggered, "Information", message, ea.DeliveryTag);

            var scheduler = await schedulerFactory.GetScheduler(cancellationToken);
            await scheduler.TriggerJob(
                new JobKey(message.JobName),
                new JobDataMap
                {
                    [WorkerJobs.ForceKey] = message.Force,
                    [WorkerJobs.RequestedByKey] = message.RequestedBy.ToString(),
                    [WorkerJobs.CorrelationIdKey] = message.CorrelationId.ToString("N")
                },
                cancellationToken);

            await channel.SafeAckAsync(logger, WorkerKey, ea.DeliveryTag);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "{WorkerKey} Payload inválido na mensagem {DeliveryTag}. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag);
            await AuditAsync(WorkerEventType.InvalidPayload, "Error", null, ea.DeliveryTag, ex);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{WorkerKey} Falha ao disparar o job {JobName}. Enviando para DLQ",
                WorkerKey, message?.JobName);
            await AuditAsync(WorkerEventType.JobFailed, "Error", message, ea.DeliveryTag, ex);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
        }
    }

    private async Task AuditAsync(WorkerEventType type, string level, TriggerJobMessage? message, ulong deliveryTag,
        Exception? ex = null)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var audit = scope.ServiceProvider.GetRequiredService<IWorkerEventLogger>();

        var properties = message is null
            ? null
            : JsonSerializer.Serialize(new { message.JobName, message.Force, message.RequestedBy, message.RequestedAt });

        await audit.WriteAsync(
            WorkerEventLog.Create(SourceName, type, level, null, message?.CorrelationId.ToString("N"), deliveryTag,
                exception: ex, properties: properties),
            CancellationToken.None);
    }
}
