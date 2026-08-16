using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record UpdateRecurringScheduleRequest(
    DateOnly EffectiveFrom,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    AvailabilityType Type,
    DateOnly? RecurrenceEndDate,
    string TimeZoneId);
