using Medora.Domain.Enums;

namespace Medora.Domain.Models;

public class WorkerEventLog
{
    private WorkerEventLog() { }

    public long Id { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public WorkerEventType EventType { get; private set; }
    public string Level { get; private set; } = string.Empty;
    public Guid? DoctorId { get; private set; }
    public string? CorrelationId { get; private set; }
    public ulong? DeliveryTag { get; private set; }
    public int? RetryCount { get; private set; }
    public long? DurationMs { get; private set; }
    public string? ErrorType { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? StackTrace { get; private set; }
    public string? Properties { get; private set; } // jsonb

    public static WorkerEventLog Create(
        string source,
        WorkerEventType eventType,
        string level,
        Guid? doctorId = null,
        string? correlationId = null,
        ulong? deliveryTag = null,
        int? retryCount = null,
        long? durationMs = null,
        Exception? exception = null,
        string? properties = null)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("The source cannot be empty.");

        return new WorkerEventLog
        {
            CreatedAt = DateTimeOffset.UtcNow,
            Source = source.Trim(),
            EventType = eventType,
            Level = level,
            DoctorId = doctorId,
            CorrelationId = correlationId,
            DeliveryTag = deliveryTag,
            RetryCount = retryCount,
            DurationMs = durationMs,
            ErrorType = exception?.GetType().Name,
            ErrorMessage = Truncate(exception?.Message, 2000),
            StackTrace = Truncate(exception?.StackTrace, 8000),
            Properties = properties
        };
    }

    private static string? Truncate(string? value, int max) =>
        value is null || value.Length <= max ? value : value[..max];
}