using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Telemedicine.Queries;

public record AppointmentRoomQuery(
    long AppointmentId,
    Guid PatientId,
    Guid DoctorId,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type
    );