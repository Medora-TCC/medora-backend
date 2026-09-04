namespace Medora.Application.Interfaces.Services.Communication;

public interface IMessageBus
{
    Task PublishAsync<T>(string queueName, T message);
}