using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public record DoctorAppointmentsQuery(
    long AppointmentId,
    Guid PatientId,
    string PatientName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    long TotalCount,
    string TimeZoneId,
    string? MeetingUrl,
    string? Platform,
    string? MeetingCode
);