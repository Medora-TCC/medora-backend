using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.Queries;

public record AppointmentScheduleQuery(
    string Id,
    DateTime StartDateTime,
    DateTime EndDateTime,
    string Time,
    AppointmentStatus? Status,
    AvailabilityType Type,
    Guid? PatientId,
    string? PatientName,
    long? AppointmentId
);
