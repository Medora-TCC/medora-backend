using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Medora.Application.Interfaces.Services;
using Medora.Application.Messages;
using Medora.Application.UseCases.Doctors.BackgroundVerifyDoctor;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Extensions;
using Medora.Worker.Observability;
using Polly.CircuitBreaker;
using Polly.Timeout;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker.Workers;

public class DoctorVerificationWorker(
    ILogger<DoctorVerificationWorker> logger,
    IServiceProvider serviceProvider,
    IConnection connection,
    WorkerMetrics metrics
) : BackgroundService
{
    private const string WorkerKey = "[Worker][DoctorVerification]";
    private const string SourceName = nameof(DoctorVerificationWorker);

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("{WorkerKey} Iniciado", WorkerKey);

        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += (_, ea) => HandleMessageAsync(channel, ea, cancellationToken);

        await channel.BasicConsumeAsync(
            queue: QueueNames.VerificationExpired,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken
        );

        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("{WorkerKey} Finalizando", WorkerKey);
        }
    }

     private async Task HandleMessageAsync(IChannel channel, BasicDeliverEventArgs ea,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        var correlationId = ea.BasicProperties.CorrelationId ?? Guid.NewGuid().ToString("N");
        var retryCount = ea.BasicProperties.GetRetryCount();
        Guid? doctorId = null;

        using var _ = logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["DeliveryTag"] = ea.DeliveryTag,
            ["Queue"] = QueueNames.VerificationExpired
        });

        try
        {
            var message = Deserialize(ea);

            if (message is null)
            {
                logger.LogWarning("{WorkerKey} Mensagem vazia. Enviando para DLQ", WorkerKey);
                metrics.DeadLettered("empty_message");
                await AuditAsync(WorkerEventType.InvalidPayload, "Warning", null, correlationId, ea.DeliveryTag, retryCount, sw);
                await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
                return;
            }

            doctorId = message.DoctorId;
            logger.LogInformation("{WorkerKey} Iniciando verificação do médico {DoctorId} (tentativa {RetryCount})",
                WorkerKey, doctorId, retryCount);

            await using var scope = serviceProvider.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<BackgroundVerifyDoctorUseCase>();
            await useCase.Verify(message.DoctorId, cancellationToken);

            sw.Stop();
            metrics.Processed(sw.ElapsedMilliseconds);
            logger.LogInformation("{WorkerKey} Verificação do médico {DoctorId} concluída em {ElapsedMs}ms",
                WorkerKey, doctorId, sw.ElapsedMilliseconds);
            await AuditAsync(WorkerEventType.VerificationSucceeded, "Information", doctorId, correlationId, ea.DeliveryTag, retryCount, sw);

            await channel.SafeAckAsync(logger, WorkerKey, ea.DeliveryTag);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "{WorkerKey} Payload inválido na mensagem {DeliveryTag}. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag);
            metrics.Failed(nameof(JsonException));
            metrics.DeadLettered("invalid_payload");
            await AuditAsync(WorkerEventType.InvalidPayload, "Error", doctorId, correlationId, ea.DeliveryTag, retryCount, sw, ex);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("{WorkerKey} Cancelado durante o processamento. Devolvendo à fila", WorkerKey);
            await AuditAsync(WorkerEventType.VerificationCancelled, "Warning", doctorId, correlationId, ea.DeliveryTag, retryCount, sw);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, true);
        }
        catch (Exception ex) when (IsInconclusive(ex) && doctorId is not null)
        {
            metrics.Failed(ex.GetType().Name);
            await ScheduleNextAttemptAsync(channel, ea, ex, doctorId.Value, correlationId, sw);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{WorkerKey} Falha ao processar médico {DoctorId} (mensagem {DeliveryTag}). Enviando para DLQ",
                WorkerKey, doctorId, ea.DeliveryTag);
            metrics.Failed(ex.GetType().Name);
            metrics.DeadLettered("non_transient_error");
            await AuditAsync(WorkerEventType.VerificationFailed, "Error", doctorId, correlationId, ea.DeliveryTag, retryCount, sw, ex);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
        }
    }

    // Inconclusivo: a API não respondeu de forma confiável mesmo após as tentativas do HttpClient.
    // O médico continua com o status e a data de verificação que tinha; a próxima tentativa fica gravada no
    // banco e o job periódico a reenfileira quando vencer. A mensagem atual é confirmada (ack).
    private async Task ScheduleNextAttemptAsync(IChannel channel, BasicDeliverEventArgs ea, Exception ex,
        Guid doctorId, string correlationId, Stopwatch sw)
    {
        try
        {
            await using var scope = serviceProvider.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<BackgroundVerifyDoctorUseCase>();
            var schedule = await useCase.RegisterInconclusive(doctorId, CancellationToken.None);

            if (schedule is null)
            {
                logger.LogWarning(ex,
                    "{WorkerKey} Resultado inconclusivo para o médico {DoctorId}, mas a verificação não está mais em andamento. Descartando",
                    WorkerKey, doctorId);
                await channel.SafeAckAsync(logger, WorkerKey, ea.DeliveryTag);
                return;
            }

            logger.LogWarning(ex,
                "{WorkerKey} Resultado inconclusivo para o médico {DoctorId} ({Attempts}ª vez desde {FirstInconclusiveAt:o}). Próxima tentativa em {NextAttemptAt:o}",
                WorkerKey, doctorId, schedule.Attempts, schedule.FirstInconclusiveAt, schedule.NextAttemptAt);

            metrics.Retried();
            await AuditAsync(WorkerEventType.VerificationRetryScheduled, "Warning", doctorId, correlationId,
                ea.DeliveryTag, schedule.Attempts, sw, ex,
                JsonSerializer.Serialize(new
                {
                    schedule.FirstInconclusiveAt,
                    schedule.NextAttemptAt
                }));
            await channel.SafeAckAsync(logger, WorkerKey, ea.DeliveryTag);
        }
        catch (Exception saveEx)
        {
            // Sem o reagendamento gravado, o médico fica como "em andamento" e o job o retoma
            // quando esse estado for considerado travado (7 dias).
            logger.LogError(saveEx,
                "{WorkerKey} Falha ao gravar o reagendamento do médico {DoctorId}. Enviando para DLQ",
                WorkerKey, doctorId);
            metrics.DeadLettered("schedule_save_failed");
            await AuditAsync(WorkerEventType.VerificationFailed, "Error", doctorId, correlationId, ea.DeliveryTag,
                0, sw, saveEx);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
        }
    }

    private async Task AuditAsync(WorkerEventType type, string level, Guid? doctorId, string correlationId,
        ulong deliveryTag, int retryCount, Stopwatch sw, Exception? ex = null, string? properties = null)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var audit = scope.ServiceProvider.GetRequiredService<IWorkerEventLogger>();

        await audit.WriteAsync(
            WorkerEventLog.Create(SourceName, type, level, doctorId, correlationId, deliveryTag,
                retryCount, sw.ElapsedMilliseconds, ex, properties),
            CancellationToken.None);
    }

    private static VerificationExpiredMessage? Deserialize(BasicDeliverEventArgs ea)
    {
        return JsonSerializer.Deserialize<VerificationExpiredMessage>(ea.Body.Span);
    }

    // Desfechos inconclusivos: timeout, circuito aberto, erro 5xx, 429 ou falha de rede/DNS (sem status HTTP).
    private static bool IsInconclusive(Exception ex) => ex switch
    {
        BrokenCircuitException => true,
        TimeoutRejectedException => true,
        HttpRequestException h => h.StatusCode is null or HttpStatusCode.TooManyRequests
            or >= HttpStatusCode.InternalServerError,
        _ => false
    };
}