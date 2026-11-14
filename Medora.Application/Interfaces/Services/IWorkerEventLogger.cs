using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Services;

public interface IWorkerEventLogger
{
    Task WriteAsync(WorkerEventLog log, CancellationToken cancellationToken);
}