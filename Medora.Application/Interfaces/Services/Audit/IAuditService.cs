using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Services.Audit;

public interface IAuditService
{
    Task RecordNowAsync(AuditEntry entry, CancellationToken cancellationToken = default);

}
