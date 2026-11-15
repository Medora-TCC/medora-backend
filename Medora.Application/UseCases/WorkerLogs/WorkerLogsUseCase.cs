using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.WorkerLogs;

public class WorkerLogsUseCase(IWorkerLogQueries workerLogQueries)
{
    private const int MaxPageSize = 100;

    public Task<WorkerLogPage> Search(WorkerLogFilter filter)
    {
        if (filter.Page < 1)
            throw new ArgumentException("A página deve ser maior que zero.");

        if (filter.PageSize is < 1 or > MaxPageSize)
            throw new ArgumentException($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");

        if (filter.From is not null && filter.To is not null && filter.From >= filter.To)
            throw new ArgumentException("A data inicial deve ser anterior à final.");

        if (filter.Search?.Length > 200)
            throw new ArgumentException("A busca pode ter no máximo 200 caracteres.");

        return workerLogQueries.Search(filter);
    }

    public async Task<WorkerLogDetail> GetById(long id) =>
        await workerLogQueries.GetById(id)
            ?? throw new NotFoundException("Evento não encontrado.");

    public Task<WorkerLogFilterOptions> GetFilterOptions() => workerLogQueries.GetFilterOptions();
}