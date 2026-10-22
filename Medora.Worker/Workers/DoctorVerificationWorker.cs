using System.Net;
using System.Text;
using System.Text.Json;
using Medora.Application.Messages;
using Medora.Application.UseCases.Doctors.BackgroundVerifyDoctor;
using Polly.CircuitBreaker;
using Polly.Timeout;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Medora.Worker.Workers;

public class DoctorVerificationWorker(
    ILogger<DoctorVerificationWorker> logger,
    IServiceProvider serviceProvider,
    IConnection connection
) : BackgroundService
{
    private const string WorkerKey = "[Worker][DoctorVerification]";

    private const string RetryCountHeader = "x-retry-count";
    private const int MaxRetries = 5;
    private const int RetryDelayMs = 30_000;
    
    private static readonly string RetryQueue = $"{QueueNames.VerificationExpired}.retry";

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("{WorkerKey} Iniciado", WorkerKey);

        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await DeclareRetryTopologyAsync(channel, cancellationToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: cancellationToken);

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

    private async Task HandleMessageAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("{WorkerKey} Iniciando busca", WorkerKey);
            var message = Deserialize(ea);

            if (message is null)
            {
                logger.LogWarning("{WorkerKey} Mensagem vazia. Enviando para DLQ", WorkerKey);
                await SafeNackAsync(channel, ea.DeliveryTag, requeue: false);
                return;
            }

            logger.LogInformation("{WorkerKey} Iniciando chamada api", WorkerKey);
            await using var scope = serviceProvider.CreateAsyncScope();
            var useCase = scope.ServiceProvider.GetRequiredService<BackgroundVerifyDoctorUseCase>();

            await useCase.Verify(message.DoctorId, cancellationToken);
            logger.LogInformation("{WorkerKey} Busca finalizada busca", WorkerKey);
            await SafeAckAsync(channel, ea.DeliveryTag);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "{WorkerKey} Payload inválido na mensagem {DeliveryTag}. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("{WorkerKey} Cancelado durante o processamento. Devolvendo à fila", WorkerKey);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: true);
        }
        catch (Exception ex) when (IsTransient(ex))
        {
            await RetryOrDeadLetterAsync(channel, ea, ex);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{WorkerKey} Falha ao processar mensagem {DeliveryTag}. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: false);
        }
    }

    private async Task RetryOrDeadLetterAsync(IChannel channel, BasicDeliverEventArgs ea, Exception ex)
    {
        var retryCount = GetRetryCount(ea.BasicProperties);

        if (retryCount >= MaxRetries)
        {
            logger.LogError(ex,
                "{WorkerKey} Mensagem {DeliveryTag} excedeu {MaxRetries} tentativas. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag, MaxRetries);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: false);
            return;
        }

        var nextAttempt = retryCount + 1;

        logger.LogWarning(ex,
            "{WorkerKey} API externa indisponível/limitada. Tentativa {Attempt}/{MaxRetries} em {Delay}s",
            WorkerKey, nextAttempt, MaxRetries, RetryDelayMs / 1000);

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
            
            await SafeAckAsync(channel, ea.DeliveryTag);
        }
        catch (Exception publishEx)
        {
            logger.LogError(publishEx,
                "{WorkerKey} Falha ao publicar na fila de retry. Devolvendo mensagem {DeliveryTag} à fila",
                WorkerKey, ea.DeliveryTag);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: true);
        }
    }
    
    private static Task DeclareRetryTopologyAsync(IChannel channel, CancellationToken ct) =>
        channel.QueueDeclareAsync(
            queue: RetryQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-message-ttl"] = RetryDelayMs,
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = QueueNames.VerificationExpired
            },
            cancellationToken: ct);

    private static VerificationExpiredMessage? Deserialize(BasicDeliverEventArgs ea)
    {
        var json = Encoding.UTF8.GetString(ea.Body.Span);
        return JsonSerializer.Deserialize<VerificationExpiredMessage>(json);
    }

    private static int GetRetryCount(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is null ||
            !properties.Headers.TryGetValue(RetryCountHeader, out var value) ||
            value is null)
        {
            return 0;
        }

        return value switch
        {
            int i => i,
            long l => (int)l,
            byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            _ => 0
        };
    }

    private async Task SafeAckAsync(IChannel channel, ulong deliveryTag)
    {
        try
        {
            await channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken: CancellationToken.None);
        }
        catch (AlreadyClosedException ex)
        {
            logger.LogWarning(ex,
                "{WorkerKey} Canal fechado ao confirmar {DeliveryTag}. A mensagem será reentregue", WorkerKey, deliveryTag);
        }
    }

    private async Task SafeNackAsync(IChannel channel, ulong deliveryTag, bool requeue)
    {
        try
        {
            await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: requeue,
                cancellationToken: CancellationToken.None);
        }
        catch (AlreadyClosedException ex)
        {
            logger.LogWarning(ex,
                "{WorkerKey} Canal fechado ao rejeitar {DeliveryTag}. A mensagem será reentregue", WorkerKey, deliveryTag);
        }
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