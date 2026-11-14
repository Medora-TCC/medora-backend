using Medora.Application.Interfaces.Services;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.Extensions.Logging;

namespace Medora.Infrastructure.Logger;

public class WorkerEventLogger(AppDbContext db, ILogger<WorkerEventLogger> logger) : IWorkerEventLogger
{
    public async Task WriteAsync(WorkerEventLog log, CancellationToken cancellationToken)
    {
        try
        {
            db.WorkerEventLogs.Add(log);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao gravar WorkerEventLog {EventType} ({Source})", log.EventType, log.Source);
        }
    }
}