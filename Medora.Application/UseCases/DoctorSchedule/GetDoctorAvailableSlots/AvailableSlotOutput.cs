using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;

public record AvailableSlotOutput(
    string Time,
    AvailabilityType Type,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    string TimeZoneId);
