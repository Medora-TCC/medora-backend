namespace Medora.Application.Dtos.Documents;

public record PrescriptionPdfInput(
    string PatientName,
    string PatientCpf,
    DateOnly PatientBirthDate,
    string DoctorName,
    string CouncilNumber,
    string CouncilState,
    string? Rqe,
    string? Specialty,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt,
    string TimeZoneId,
    string ContentText,
    Guid DocumentPublicId,
    /// <summary>
    /// URL destino do QR Code.
    /// </summary>
    string QrTargetUrl);
