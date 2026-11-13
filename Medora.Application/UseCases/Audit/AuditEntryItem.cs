using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Audit;

public record AuditEntryItem
{
    public long Id { get; init; }
    public string? UserEmail { get; init; }
    public string? ExceptionType { get; init; }
    public long? DurationMs { get; init; }
    public string? TraceId { get; init; }
    public DateTime OccurredAtUtc { get; init; }
    public Guid? UserId { get; init; }
    public string? Role { get; init; }
    public string? IpAddress { get; init; }
    public string? HttpMethod { get; init; }
    public string? Endpoint { get; init; }
    public string? Process { get; init; }
    public string? ResourceType { get; init; }
    public string? ResourceId { get; init; }
    public AuditResult Result { get; init; }
    public int? StatusCode { get; init; }
    public string? ErrorCode { get; init; }
    public string? MetadataJson { get; init; }
}
