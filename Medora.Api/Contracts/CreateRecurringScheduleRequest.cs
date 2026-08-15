using Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;

namespace Medora.Api.Contracts;

public record CreateRecurringScheduleRequest(
    int SlotDurationMinutes,
    DateOnly RecurrenceStartDate,
    DateOnly? RecurrenceEndDate,
    string TimeZoneId,
    List<WeeklyShiftInput> Shifts);
