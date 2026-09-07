using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.ScheduleAppointment;

public record ScheduleAppointmentInput(
    Guid UserId,
    Guid DoctorId,
    DateOnly Date,
    TimeOnly SlotTime,
    AvailabilityType Type);
