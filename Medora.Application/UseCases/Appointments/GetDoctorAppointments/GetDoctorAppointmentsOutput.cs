using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public record DoctorAppointmentsOutput(
    long AppointmentId,
    Guid PatientId,
    string PatientName,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    string LocalStartDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    string TimeZoneId,
    string? MeetingUrl,
    string? Platform,
    string? MeetingCode
    );
    
public record GetDoctorAppointmentsOutput(
    IReadOnlyList<DoctorAppointmentsOutput> Items,
    int Page,
    int PageSize,
    long TotalCount);
