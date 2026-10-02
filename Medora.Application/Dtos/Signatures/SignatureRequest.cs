namespace Medora.Application.Dtos.Signatures;

/// <summary>
/// Quem <b>deveria</b> assinar. Popula o destinatário no serviço externo e, no
/// Nível C, seleciona a credencial no PSC. ATENÇÃO!!!!!: Nunca é copiado para
/// <c>AssertedSignerAttributesJson</c>: gravar um CPF que o certificado não
/// afirma não é evidência que o cara assinou.
/// </summary>
public record RequestedSigner(
    string DisplayName,
    string Email,
    string? Cpf,
    string? CouncilNumber,
    string? CouncilState);

public record SignatureRequest(
    string IdempotencyKey,
    string FileName,
    byte[] UnsignedPdf,
    string UnsignedHash,
    RequestedSigner Signer);

public record SignatureSubmission(string ExternalId, bool IsComplete);
