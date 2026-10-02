namespace Medora.Application.UseCases.Prescriptions.Issue;

/// <summary>
/// O <see cref="SecretCode"/> é devolvido uma única vez, para entrega ao paciente
/// pelo aplicativo e pelo e-mail. Ele não é impresso no PDF.
/// </summary>
public record IssuePrescriptionOutput(
    Guid PublicId,
    string SecretCode,
    long DocumentSignatureId,
    string VerificationUrl);
