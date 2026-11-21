namespace Medora.Application.UseCases.MedicalRecords.Search;

public enum MedicalRecordStatusFilter
{
    All,
    InProgress,
    Finalized
}
 
public record SearchMedicalRecordsInput(
    Guid UserId,
    int Page,
    int PageSize,
    string? Name,
    string? Cpf,
    MedicalRecordStatusFilter Status,
    DateOnly? DateFrom,
    DateOnly? DateTo);

