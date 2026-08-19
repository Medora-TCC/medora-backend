using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;

public record CreateSpecificAvailabilityInput(
    Guid UserId,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    AvailabilityType Type,
    string TimeZoneId);
