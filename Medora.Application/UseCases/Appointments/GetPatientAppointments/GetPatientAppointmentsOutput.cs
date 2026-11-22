using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public record PatientAppointmentOutput(
    long AppointmentId,
    string? MeetingCode,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    string LocalStartDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    Guid DoctorId,
    string DoctorName,
    // muda quando o médico troca a foto (null = sem foto): o app usa no endereço para não mostrar a antiga do cache
    long? DoctorPhotoVersion);

public record GetPatientAppointmentsOutput(
    IReadOnlyList<PatientAppointmentOutput> Items,
    int Page,
    int PageSize,
    long TotalCount);
