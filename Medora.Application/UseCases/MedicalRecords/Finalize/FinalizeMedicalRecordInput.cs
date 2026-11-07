using Medora.Domain.Enums;

namespace Medora.Application.UseCases.MedicalRecords.Finalize;

public record FinalizeMedicalRecordInput(
    long MedicalRecordId,
    Guid ActingUserId,
    SigningMode Mode = SigningMode.Automatic);
