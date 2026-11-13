using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record FinalizeMedicalRecordRequest(SigningMode Mode = SigningMode.Automatic);
