using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointmentsUseCase;

public record DoctorAppointmentQuery(
    long AppointmentId,
    Guid PatientId,
    string PatientName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    string TimeZoneId,
    string? MeetingUrl,
    string? Platform,
    string? MeetingCode
    );