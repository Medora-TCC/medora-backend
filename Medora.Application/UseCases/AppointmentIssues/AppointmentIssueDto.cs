using Medora.Domain.Enums;

namespace Medora.Application.UseCases.AppointmentIssues;

public record AppointmentIssueDto(
    long Id,
    long AppointmentId,
    AppointmentIssueReason Reason,
    string ReasonLabel,
    AppointmentIssueStatus Status,
    AppointmentIssueResolution? Resolution,
    DateTime CreatedAt,
    DateTimeOffset? ResolvedAt);
