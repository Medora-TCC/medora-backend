using System;
using System.Collections.Generic;
using System.Text;
using Medora.Domain.Models;
using System.Threading.Channels;
namespace Medora.Infrastructure.Audit;

public class AuditQueue
{
    private const int Capacity = 10_000;

    private readonly Channel<AuditEntry> _channel = Channel.CreateBounded<AuditEntry>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });

    public ChannelWriter<AuditEntry> Writer => _channel.Writer;
    public ChannelReader<AuditEntry> Reader => _channel.Reader;
}
