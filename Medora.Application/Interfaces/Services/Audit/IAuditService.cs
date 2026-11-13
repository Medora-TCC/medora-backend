using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Services.Audit;

public interface IAuditService
{
    ValueTask EnqueueAsync(AuditEntry entry, CancellationToken cancellationToken = default);

    Task RecordNowAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}
