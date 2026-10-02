namespace Medora.Application.Dtos.Documents;

public record MedicalRecordPdfInput(
    string PatientName,
    string PatientCpf,
    DateOnly PatientBirthDate,
    string DoctorName,
    string CouncilNumber,
    string CouncilState,
    string? Rqe,
    DateTimeOffset AppointmentAt,
    string ContentJson,
    Guid DocumentPublicId);
