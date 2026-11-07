namespace Medora.Application.UseCases.Signatures.AuthorizeSignature;

public record AuthorizeSignatureInput(Guid UserId, long SignatureId);
