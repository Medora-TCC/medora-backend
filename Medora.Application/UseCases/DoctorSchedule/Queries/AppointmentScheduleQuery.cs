using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.Queries;

public record AppointmentScheduleQuery(
    long ScheduleId,
    TimeOnly SlotTime,
    DateTime StartDateTime,
    DateTime EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    Guid? PatientId,
    string? PatientName,
    long? AppointmentId
);
