namespace Medora.Domain.Enums;

/// <summary>
/// Predefined problems a patient can report about a teleconsultation. There is no free text on
/// purpose, so the platform does not receive health data in a report (LGPD: data minimization).
/// </summary>
public enum AppointmentIssueReason
{
    DoctorNoShow,
    CallDropped,
    AudioOrVideoProblem,
    DoctorLate,
    EndedEarly
}
