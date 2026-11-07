using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Signatures.ListDoctorSignatures;

public record DoctorSignatureQuery
{
    public long SignatureId { get; init; }
    public SignatureStatus Status { get; init; }
    public bool HasEnvelope { get; init; }
    public long MedicalRecordId { get; init; }
    public Guid? PrescriptionPublicId { get; init; }
    public long AppointmentId { get; init; }
    public string PatientName { get; init; } = null!;
    public int AttemptCount { get; init; }
    public DateTime? FrozenAt { get; init; }
    public DateTime? QueuedAt { get; init; }
    public long TotalCount { get; init; }
}
