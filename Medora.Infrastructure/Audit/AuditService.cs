using Medora.Application.Interfaces.Services.Audit;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Audit;

public class AuditService(AuditQueue queue, IServiceScopeFactory scopeFactory) : IAuditService
{
    public ValueTask EnqueueAsync(AuditEntry entry, CancellationToken cancellationToken = default) =>
        queue.Writer.WriteAsync(entry, cancellationToken);

    public async Task RecordNowAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.AuditEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
    }
}