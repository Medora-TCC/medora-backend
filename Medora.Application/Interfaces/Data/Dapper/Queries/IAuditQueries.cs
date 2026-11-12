using Medora.Application.UseCases.Audit;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IAuditQueries
{
    Task<AuditPage> Search(AuditFilter filter);
}
