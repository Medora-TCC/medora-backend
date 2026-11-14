using System.Text;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Extensions;

public static class ReadOnlyBasicProperties
{
    private const string RetryCountHeader = "x-retry-count";
    
    public static int GetRetryCount(this IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is null ||
            !properties.Headers.TryGetValue(RetryCountHeader, out var value) || value is null)
            return 0;

        return value switch
        {
            int i => i,
            long l => (int)l,
            byte[] b when int.TryParse(Encoding.UTF8.GetString(b), out var p) => p,
            _ => 0
        };
    }
}