using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;

public record UpdateRecurringScheduleInput(
    Guid UserId,
    long ScheduleId,
    DateOnly EffectiveFrom,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    AvailabilityType Type,
    DateOnly? RecurrenceEndDate,
    string TimeZoneId);
