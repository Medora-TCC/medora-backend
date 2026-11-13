using Medora.Application.Interfaces.Data.Dapper.Queries;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Audit;

public class SearchAuditEntriesUseCase(IAuditQueries auditQueries)
{
    private const int MaxPageSize = 100;

    public Task<AuditPage> Execute(AuditFilter filter)
    {
        if (filter.Page < 1)
            throw new ArgumentException("A página deve ser maior que zero.");

        if (filter.PageSize is < 1 or > MaxPageSize)
            throw new ArgumentException($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");

        if (filter.From is not null && filter.To is not null && filter.From >= filter.To)
            throw new ArgumentException("A data inicial deve ser anterior à final.");

        return auditQueries.Search(filter);
    }
}