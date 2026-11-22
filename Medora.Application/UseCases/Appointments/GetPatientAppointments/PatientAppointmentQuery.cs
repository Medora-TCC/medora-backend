using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public record PatientAppointmentQuery(
    long AppointmentId,
    string? MeetingCode,
    DateTime StartDateTime,
    DateTime EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    string TimeZoneId,
    Guid DoctorId,
    string DoctorName,
    long? DoctorPhotoVersion,
    long TotalCount);
