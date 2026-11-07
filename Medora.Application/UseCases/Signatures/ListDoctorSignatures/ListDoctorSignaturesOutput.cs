using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Signatures.ListDoctorSignatures;

public record DoctorSignatureOutput(
    long SignatureId,
    DocumentCategory DocumentKind,
    SignatureStatus Status,
    bool HasEnvelope,
    long MedicalRecordId,
    Guid? PrescriptionPublicId,
    long AppointmentId,
    string PatientName,
    int AttemptCount,
    DateTimeOffset? FrozenAt,
    DateTimeOffset? QueuedAt);

public record ListDoctorSignaturesOutput(
    IReadOnlyList<DoctorSignatureOutput> Items,
    int Page,
    int PageSize,
    long TotalCount);
