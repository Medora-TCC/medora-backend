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

    private const string RetryCountHeader = "x-retry-count";
    private const int MaxRetries = 5;
    private const int RetryDelayMs = 60_000;

    private static readonly string RetryQueue = $"{QueueNames.VerificationExpired}.retry";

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
        catch (Exception ex) when (IsTransient(ex))
        {
            metrics.Failed(ex.GetType().Name);
            await RetryOrDeadLetterAsync(channel, ea, ex, doctorId, correlationId, sw);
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

    private async Task RetryOrDeadLetterAsync(IChannel channel, BasicDeliverEventArgs ea, Exception ex,
        Guid? doctorId, string correlationId, Stopwatch sw)
    {
        var retryCount = ea.BasicProperties.GetRetryCount();

        if (retryCount >= MaxRetries)
        {
            logger.LogError(ex,
                "{WorkerKey} Médico {DoctorId} excedeu {MaxRetries} tentativas. Enviando para DLQ",
                WorkerKey, doctorId, MaxRetries);
            metrics.DeadLettered("max_retries");
            await AuditAsync(WorkerEventType.VerificationDeadLettered, "Error", doctorId, correlationId, ea.DeliveryTag, retryCount, sw, ex);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false);
            return;
        }

        var nextAttempt = retryCount + 1;
        logger.LogWarning(ex,
            "{WorkerKey} API externa indisponível. Médico {DoctorId}, tentativa {Attempt}/{MaxRetries} em {DelaySeconds}s",
            WorkerKey, doctorId, nextAttempt, MaxRetries, RetryDelayMs / 1000);

        try
        {
            var headers = ea.BasicProperties.Headers is null
                ? new Dictionary<string, object?>()
                : new Dictionary<string, object?>(ea.BasicProperties.Headers);

            headers[RetryCountHeader] = nextAttempt;

            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = ea.BasicProperties.ContentType,
                Headers = headers
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: RetryQueue,
                mandatory: true,
                basicProperties: properties,
                body: ea.Body,
                cancellationToken: CancellationToken.None);

            metrics.Retried();
            await AuditAsync(WorkerEventType.VerificationRetryScheduled, "Warning", doctorId, correlationId, ea.DeliveryTag, nextAttempt, sw, ex);
            await channel.SafeAckAsync(logger, WorkerKey, ea.DeliveryTag);
        }
        catch (Exception publishEx)
        {
            logger.LogError(publishEx,
                "{WorkerKey} Falha ao publicar na fila de retry. Devolvendo mensagem {DeliveryTag} à fila",
                WorkerKey, ea.DeliveryTag);
            await AuditAsync(WorkerEventType.VerificationFailed, "Error", doctorId, correlationId, ea.DeliveryTag, retryCount, sw, publishEx);
            await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, true);
        }
    }
   
    private async Task AuditAsync(WorkerEventType type, string level, Guid? doctorId, string correlationId,
        ulong deliveryTag, int retryCount, Stopwatch sw, Exception? ex = null)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var audit = scope.ServiceProvider.GetRequiredService<IWorkerEventLogger>();

        await audit.WriteAsync(
            WorkerEventLog.Create(SourceName, type, level, doctorId, correlationId, deliveryTag,
                retryCount, sw.ElapsedMilliseconds, ex),
            CancellationToken.None);
    }

    private static VerificationExpiredMessage? Deserialize(BasicDeliverEventArgs ea)
    {
        return JsonSerializer.Deserialize<VerificationExpiredMessage>(ea.Body.Span);
    }

    private static bool IsTransient(Exception ex) => ex switch
    {
        BrokenCircuitException => true,
        TimeoutRejectedException => true,
        HttpRequestException h => h.StatusCode is null or HttpStatusCode.TooManyRequests
            or >= HttpStatusCode.InternalServerError,
        _ => false
    };
}