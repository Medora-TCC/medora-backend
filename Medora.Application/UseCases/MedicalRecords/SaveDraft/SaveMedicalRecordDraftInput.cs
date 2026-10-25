namespace Medora.Application.UseCases.MedicalRecords.SaveDraft;

public record SaveMedicalRecordDraftInput(Guid UserId, long AppointmentId, string ContentJson);
