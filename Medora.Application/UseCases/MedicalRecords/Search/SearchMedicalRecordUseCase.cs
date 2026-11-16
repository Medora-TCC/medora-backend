using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.MedicalRecords.Search;

public class SearchMedicalRecordsUseCase(
    IDoctorQueries doctorQueries,
    IMedicalRecordQueries medicalRecordQueries)
{
    public const int MaxPageSize = 50;
    private const int MaxNameLength = 200;

    public async Task<SearchMedicalRecordsOutput> Execute(SearchMedicalRecordsInput input, CancellationToken cancellationToken = default)
    {
        var doctorId = await doctorQueries.GetDoctorIdByUserId(input.UserId)
            ?? throw new UnauthorizedAccessException("Só médicos podem consultar prontuários.");

        var page = Math.Max(1, input.Page);
        var pageSize = Math.Clamp(input.PageSize, 1, MaxPageSize);

        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            name = null;
        else if (name.Length > MaxNameLength)
            name = name[..MaxNameLength];

        var cpf = input.Cpf is null ? null : new string(input.Cpf.Where(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(cpf))
            cpf = null;

        bool? isFinalized = input.Status switch
        {
            MedicalRecordStatusFilter.InProgress => false,
            MedicalRecordStatusFilter.Finalized => true,
            _ => null
        };

        var dateFrom = input.DateFrom;
        var dateTo = input.DateTo;
        if (dateFrom is not null && dateTo is not null && dateFrom > dateTo)
            (dateFrom, dateTo) = (dateTo, dateFrom);

        var filter = new MedicalRecordSearchFilter(
            doctorId,
            name,
            cpf,
            isFinalized,
            dateFrom,
            dateTo,
            Offset: (page - 1) * pageSize,
            Limit: pageSize);

        var result = await medicalRecordQueries.SearchByDoctor(filter, cancellationToken);

        return new SearchMedicalRecordsOutput(result.Items, result.TotalCount, page, pageSize);
    }
}