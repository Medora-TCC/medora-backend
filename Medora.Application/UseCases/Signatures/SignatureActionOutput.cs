using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Signatures;

public record SignatureActionOutput(long SignatureId, SignatureStatus Status);
