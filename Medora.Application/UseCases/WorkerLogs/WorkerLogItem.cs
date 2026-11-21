using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.WorkerLogs;

public record WorkerLogItem
{
    public long Id { get; init; }
    public DateTime CreatedAt { get; init; }
    public string Source { get; init; } = string.Empty;
    public string EventType { get; init; } = string.Empty;
    public string Level { get; init; } = string.Empty;
    public Guid? DoctorId { get; init; }
    public string? DoctorName { get; init; }
    public string? CorrelationId { get; init; }
    public int? RetryCount { get; init; }
    public long? DurationMs { get; init; }
    public string? ErrorType { get; init; }
    public string? ErrorMessage { get; init; }
}