using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.Queries;

public record AvailableSlotQuery(
    DateOnly Date,
    TimeOnly SlotTime,
    AvailabilityType Type,
    DateTime StartDateTime,
    DateTime EndDateTime,
    string TimeZoneId);
