using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Prescriptions.Issue;

public record IssuePrescriptionInput(
    long MedicalRecordId,
    Guid ActingUserId,
    string ContentText,
    int ValidForDays,
    SigningMode Mode = SigningMode.Automatic);
