namespace Medora.Application.Interfaces.Services.Communication;

public interface IMessageBus
{
    Task PublishAsync<T>(string queueName, T message, CancellationToken ct = default);
    Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, CancellationToken ct = default);
}