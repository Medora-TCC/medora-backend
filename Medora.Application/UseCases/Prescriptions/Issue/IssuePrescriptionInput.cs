namespace Medora.Application.UseCases.Prescriptions.Issue;

public record IssuePrescriptionInput(
    long MedicalRecordId,
    Guid ActingUserId,
    string ContentText,
    int ValidForDays);
