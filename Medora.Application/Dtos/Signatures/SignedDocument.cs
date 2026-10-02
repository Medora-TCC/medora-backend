using Medora.Domain.Enums;

namespace Medora.Application.Dtos.Signatures;

public record SignedDocument(
    byte[] Content,
    string Hash,
    SignatureType Type,
    DateTimeOffset SignedAt,
    string AssertedSignerAttributesJson);
