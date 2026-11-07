using System.Globalization;
using Medora.Application.UseCases.MedicalRecords.GetByAppointment;

namespace Medora.Application.UseCases.MedicalRecords;

public record PatientSummaryRecord(
    Guid Id,
    string Name,
    string BirthDate,
    string Sex,
    string Cpf
)
{
    public static PatientSummaryRecord From(MedicalRecordPersonalData source) => new(
        source.Id,
        source.Name,
        source.BirthDate.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("pt-BR")),
        source.Sex.ToString(),
        source.Cpf);
};