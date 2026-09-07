using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record ScheduleAppointmentRequest(Guid DoctorId, DateOnly Date, TimeOnly SlotTime, AvailabilityType Type);
