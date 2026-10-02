using Medora.Domain.Enums;

namespace Medora.Application.UseCases.MedicalRecords.Finalize;

public record FinalizeMedicalRecordOutput(
    long MedicalRecordId,
    long DocumentSignatureId,
    string UnsignedHash,
    SignatureStatus SignatureStatus);
