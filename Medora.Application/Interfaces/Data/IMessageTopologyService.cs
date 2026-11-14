namespace Medora.Application.Interfaces.Data;

public interface IMessageTopologyService
{
    Task DeclareQueuesAsync(CancellationToken ct);
}