namespace Medora.Application.UseCases.MedicalRecords;

public record PatientSummaryRecord
(
    Guid Id,
    string Name,
    string BirthDate,
    string Gender,
    string Cpf,
    long RecordNumber,
    long AppointmentNumber
);