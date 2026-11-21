namespace Medora.Application.UseCases.MedicalRecords.GetByPatient;

public record PatientMedicalRecordOutput(
    long Id,
    long AppointmentId,
    string JsonContent,
    DateTime DateCreated,
    bool IsFinalized,
    bool IsDeleted
    );