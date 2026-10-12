using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.Queries;

public record DailyScheduleSlotQuery(
    long ScheduleId,
    bool IsRecurring,
    TimeOnly StartTime,
    TimeOnly EndTime,
    SlotStatus Status,
    AvailabilityType Type,
    long? BlockId
);
