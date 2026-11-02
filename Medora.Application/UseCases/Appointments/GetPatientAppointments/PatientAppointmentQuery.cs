using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public record PatientAppointmentQuery(
    long AppointmentId,
    DateTime StartDateTime,
    DateTime EndDateTime,
    AppointmentStatus Status,
    CancellationReason? CancellationReason,
    AvailabilityType Type,
    string TimeZoneId,
    Guid DoctorId,
    string DoctorName,
    long TotalCount);
