using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;

public record CreateRecurringScheduleInput(
    Guid UserId,
    int SlotDurationMinutes,
    DateOnly RecurrenceStartDate,
    DateOnly? RecurrenceEndDate,
    string TimeZoneId,
    List<WeeklyShiftInput> Shifts);

public record WeeklyShiftInput(
    DayOfWeek WeekDay,
    TimeOnly StartTime,
    TimeOnly EndTime,
    AvailabilityType Type);
