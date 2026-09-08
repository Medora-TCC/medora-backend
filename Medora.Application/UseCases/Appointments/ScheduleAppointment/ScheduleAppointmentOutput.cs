using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.ScheduleAppointment;

public record ScheduleAppointmentOutput(
    long AppointmentId,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type);
