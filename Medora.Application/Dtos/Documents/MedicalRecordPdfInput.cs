using Medora.Domain.Enums;

namespace Medora.Application.Dtos.Documents;

public record MedicalRecordPdfInput(
    string PatientName,
    string PatientCpf,
    DateOnly PatientBirthDate,
    string DoctorName,
    string CouncilNumber,
    string CouncilState,
    string? Rqe,
    string? Specialty,
    DateTimeOffset AppointmentAt,
    AvailabilityType AppointmentType,
    DateTimeOffset SignedAt,
    string TimeZoneId,
    string ContentJson,
    Guid DocumentPublicId);
