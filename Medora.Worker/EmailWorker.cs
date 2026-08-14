using System.Text;
using System.Text.Json;
using Medora.Application.Messages;
using Medora.Application.UseCases.Communications;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker;

public class EmailWorker(ILogger<EmailWorker> logger, IServiceProvider serviceProvider, IConnection connection) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Worker emails iniciado");
        
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        
        await QueueConfig(channel);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var json = Encoding.UTF8.GetString(body);
            var message = JsonSerializer.Deserialize<SendEmailMessage>(json);

            if (message != null)
            {
                using var scope = serviceProvider.CreateScope();

                try
                {
                    var sendEmailUseCase = scope.ServiceProvider.GetRequiredService<SendEmailUseCase>();

                    var emailDto = new SendEmailMessage(
                        To: message.To,
                        Subject: message.Subject,
                        TemplateName: message.TemplateName,
                        Parameters: message.Parameters
                    );

                    await sendEmailUseCase.SendEmail(emailDto);

                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Erro ao processar email");
                    await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                }
                
            }
        };
        
        await channel.BasicConsumeAsync(queue: "email_queue", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (TaskCanceledException)
        {
            logger.LogInformation("Worker emails desligando...");
        }
    }
    
    private async Task QueueConfig(IChannel channel)
    {
        const string emailQueueName = "email_queue";
        const string emailExchangeDlx = "email_dlx";
        const string emailDlq = "email_dlq";

        await channel.ExchangeDeclareAsync(exchange: emailExchangeDlx, type: ExchangeType.Direct, durable: true);

        await channel.QueueDeclareAsync(queue: emailDlq, durable: true, exclusive: false, autoDelete: false,
            arguments: null);
        
        await channel.QueueBindAsync(queue: emailDlq, exchange: emailExchangeDlx, routingKey: emailDlq);

        var arguments = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", emailExchangeDlx },
            { "x-dead-letter-routing-key", emailDlq }
        };

        await channel.QueueDeclareAsync(
            queue: emailQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments);
    }
}