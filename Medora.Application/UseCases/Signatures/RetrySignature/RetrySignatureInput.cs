namespace Medora.Application.UseCases.Signatures.RetrySignature;

public record RetrySignatureInput(Guid UserId, long SignatureId);
