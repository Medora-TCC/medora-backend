using Medora.Domain.Enums;

namespace Medora.Application.UseCases.MedicalRecords.GetByAppointment;

public record MedicalRecordPersonalData(
    Guid Id,
    string Name,
    string Cpf,
    DateOnly BirthDate,
    Sex Sex
    );