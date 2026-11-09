using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Medora.Infrastructure.Extensions;

public static class ChannelExtensions
{
    public static async Task SafeAckAsync(this IChannel channel, ILogger logger, string workerKey, ulong deliveryTag)
    {
        try
        {
            await channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken: CancellationToken.None);
        }
        catch (AlreadyClosedException ex)
        {
            logger.LogWarning(ex,
                "{WorkerKey} Canal fechado ao confirmar {DeliveryTag}. A mensagem será reentregue", workerKey,
                deliveryTag);
        }
    }
    
    public static async Task SafeNackAsync(this IChannel channel, ILogger logger, string workerKey, ulong deliveryTag, bool requeue)
    {
        try
        {
            await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: requeue,
                cancellationToken: CancellationToken.None);
        }
        catch (AlreadyClosedException ex)
        {
            logger.LogWarning(ex,
                "{WorkerKey} Canal fechado ao rejeitar {DeliveryTag}. A mensagem será reentregue", workerKey,
                deliveryTag);
        }
    }
}