using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using Medora.Application.Messages;
using Medora.Application.UseCases.Communications;
using Medora.Infrastructure.Configuration;
using Medora.Infrastructure.Extensions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Medora.Worker.Workers;

public class EmailWorker(
    ILogger<EmailWorker> logger,
    IServiceProvider serviceProvider,
    IConnection connection) : BackgroundService
{
    private const string WorkerKey = "[Worker][EmailWorker]";
    private const string RetryCountHeader = "x-retry-count";
    private const int MaxRetries = 5;

    private static readonly string RetryQueue = MessageTopologyService.RetryQueueOf(QueueNames.Email);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("{WorkerKey} iniciado", WorkerKey);
        
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true,
                consumerDispatchConcurrency: 10),
            stoppingToken);

        channel.ChannelShutdownAsync += (_, args) =>
        {
            logger.LogWarning("{WorkerKey} Canal encerrado: {Reason}", WorkerKey, args.ReplyText);
            return Task.CompletedTask;
        };

        await channel.BasicQosAsync(0, 10, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, ea) => HandleAsync(channel, ea, stoppingToken);

        await channel.BasicConsumeAsync(QueueNames.Email, autoAck: false, consumer, stoppingToken);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { logger.LogInformation("{WorkerKey} finalizando", WorkerKey); }
    }

    private enum Outcome { Ack, Retry, DeadLetter, Requeue }

    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken ct)
    {
        Outcome outcome;
        Exception? error = null;

        try
        {
            var message = JsonSerializer.Deserialize<SendEmailMessage>(ea.Body.Span);

            if (message is null)
            {
                logger.LogWarning("{WorkerKey} Mensagem vazia. Enviando para DLQ", WorkerKey);
                outcome = Outcome.DeadLetter;
            }
            else
            {
                await using var scope = serviceProvider.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<SendEmailUseCase>().SendEmail(message);
                outcome = Outcome.Ack;
            }
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "{WorkerKey} Payload inválido {DeliveryTag}. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag);
            outcome = Outcome.DeadLetter;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            outcome = Outcome.Requeue;
        }
        catch (Exception ex) when (IsTransient(ex))
        {
            error = ex;
            outcome = Outcome.Retry;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{WorkerKey} Falha permanente na mensagem {DeliveryTag}. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag);
            outcome = Outcome.DeadLetter;
        }
        
        switch (outcome)
        {
            case Outcome.Ack:        await channel.SafeAckAsync(logger, WorkerKey, ea.DeliveryTag); break;
            case Outcome.DeadLetter: await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, false); break;
            case Outcome.Requeue:    await channel.SafeNackAsync(logger, WorkerKey, ea.DeliveryTag, true); break;
            case Outcome.Retry:      await RetryOrDeadLetterAsync(channel, ea, error!); break;
        }
    }

    private async Task RetryOrDeadLetterAsync(IChannel channel, BasicDeliverEventArgs ea, Exception ex)
    {
        var retryCount = ea.BasicProperties.GetRetryCount();

        if (retryCount >= MaxRetries)
        {
            logger.LogError(ex, "{WorkerKey} Mensagem {DeliveryTag} excedeu {Max} tentativas. Enviando para DLQ",
                WorkerKey, ea.DeliveryTag, MaxRetries);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: false);
            return;
        }

        var nextAttempt = retryCount + 1;
        logger.LogWarning(ex, "{WorkerKey} Falha transitória. Tentativa {Attempt}/{Max} em {Delay}s",
            WorkerKey, nextAttempt, MaxRetries, MessageTopologyService.EmailRetryDelayMs / 1000);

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
                "{WorkerKey} Falha ao publicar no retry. Devolvendo {DeliveryTag} à fila", WorkerKey, ea.DeliveryTag);
            await SafeNackAsync(channel, ea.DeliveryTag, requeue: true);
        }
    }

    private static bool IsTransient(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            switch (e)
            {
                case FileNotFoundException:
                case DirectoryNotFoundException:
                case JsonException:
                case ArgumentException:
                    return false;

                case SmtpCommandException smtp:
                    return (int)smtp.StatusCode is >= 400 and < 500;

                case SocketException:
                case IOException:
                case TimeoutException:
                case ServiceNotConnectedException:
                    return true;
            }
        }
        return false;
    }

    private async Task SafeAckAsync(IChannel channel, ulong tag)
    {
        try { await channel.BasicAckAsync(tag, multiple: false, CancellationToken.None); }
        catch (AlreadyClosedException ex)
        {
            logger.LogWarning(ex, "{WorkerKey} Canal fechado ao confirmar {Tag}. Será reentregue", WorkerKey, tag);
        }
    }

    private async Task SafeNackAsync(IChannel channel, ulong tag, bool requeue)
    {
        try { await channel.BasicNackAsync(tag, multiple: false, requeue, CancellationToken.None); }
        catch (AlreadyClosedException ex)
        {
            logger.LogWarning(ex, "{WorkerKey} Canal fechado ao rejeitar {Tag}. Será reentregue", WorkerKey, tag);
        }
    }
}