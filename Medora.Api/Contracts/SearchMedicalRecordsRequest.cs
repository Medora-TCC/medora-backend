using Medora.Application.UseCases.MedicalRecords.Search;

namespace Medora.Api.Contracts;

public class SearchMedicalRecordsRequest
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Name { get; init; }
    public string? Cpf { get; init; }
    public MedicalRecordStatusFilter Status { get; init; } = MedicalRecordStatusFilter.All;
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }

};