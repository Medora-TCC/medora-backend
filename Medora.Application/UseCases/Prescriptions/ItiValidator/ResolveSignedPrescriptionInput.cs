namespace Medora.Application.UseCases.Prescriptions.ItiValidator;

public record ResolveSignedPrescriptionInput(Guid PublicId, string? SecretCode);

public enum ResolveOutcome
{
    Ok,
    Unauthorized,
    NotFound,

    /// <summary>
    /// Os bytes não batem com o hash.
    /// </summary>
    IntegrityMismatch
}

public record ResolveSignedPrescriptionOutput(ResolveOutcome Outcome, string? DownloadUrl);
