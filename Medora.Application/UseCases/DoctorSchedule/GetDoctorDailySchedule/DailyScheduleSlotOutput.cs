using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;

public record DailyScheduleSlotOutput(
    long ScheduleId,
    bool IsRecurring,
    string StartTime,
    string EndTime,
    SlotStatus Status,
    AvailabilityType Type,
    long? BlockId
);
