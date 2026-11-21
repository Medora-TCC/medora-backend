using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.WorkerLogs;

public record WorkerLogDetail : WorkerLogItem
{
    public string? StackTrace { get; init; }
    public string? Properties { get; init; }
}
