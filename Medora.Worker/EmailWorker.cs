using System.Text;
using System.Text.Json;
using Medora.Application.Messages;
using Medora.Application.UseCases.Communications;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker;

public class EmailWorker(IServiceProvider serviceProvider, IConnection connection) : BackgroundService
{
    protected override async Task<Task> ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(queue: "email_queue", durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var json = Encoding.UTF8.GetString(body);
            var message = JsonSerializer.Deserialize<SendEmailMessage>(json);

            if (message != null)
            {
                using var scope = serviceProvider.CreateScope();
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
        };
        
        await channel.BasicConsumeAsync(queue: "email_queue", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        return Task.CompletedTask;
    }
}