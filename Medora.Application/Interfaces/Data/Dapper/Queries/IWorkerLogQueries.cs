using Medora.Application.UseCases.WorkerLogs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IWorkerLogQueries
{
    Task<WorkerLogPage> Search(WorkerLogFilter filter);
    Task<WorkerLogDetail?> GetById(long id);
    Task<WorkerLogFilterOptions> GetFilterOptions();
}