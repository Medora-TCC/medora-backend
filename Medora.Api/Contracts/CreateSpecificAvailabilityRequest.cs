using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record CreateSpecificAvailabilityRequest(
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    AvailabilityType Type,
    string TimeZoneId);
