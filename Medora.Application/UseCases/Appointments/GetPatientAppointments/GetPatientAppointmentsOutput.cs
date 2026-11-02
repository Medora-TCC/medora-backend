using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public record PatientAppointmentOutput(
    long AppointmentId,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    string LocalStartDateTime,
    AppointmentStatus Status,
    CancellationReason? CancellationReason,
    AvailabilityType Type,
    Guid DoctorId,
    string DoctorName);

public record GetPatientAppointmentsOutput(
    IReadOnlyList<PatientAppointmentOutput> Items,
    int Page,
    int PageSize,
    long TotalCount);
