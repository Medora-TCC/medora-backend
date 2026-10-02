namespace Medora.Application.Dtos.Signatures;

/// <summary>
/// O que o certificado <b>de fato afirmou</b> sobre o signatário de um PDF assinado.
/// Nunca é preenchido a partir do signatário solicitado.
/// </summary>
public record SignedPdfReport(
    bool HasSignature,
    string? SubFilter,
    string? SignerSubject,
    string? IssuerSubject,
    IReadOnlyList<string> ChainSubjects,
    string? Cpf,
    string? Cnpj,
    string? CouncilNumber,
    string? CouncilState,
    string? Rqe,
    bool HasTimestamp,
    DateTimeOffset? TimestampAt)
{
    public static SignedPdfReport Unsigned() =>
        new(false, null, null, null, [], null, null, null, null, null, false, null);
}
