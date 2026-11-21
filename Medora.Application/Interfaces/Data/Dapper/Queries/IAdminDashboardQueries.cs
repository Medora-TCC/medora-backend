using Medora.Application.UseCases.Admin.Dashboard;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IAdminDashboardQueries
{
    Task<CredentialsOverview> GetCredentialsOverview(DateTime verifiedSince, DateTime suspendedBefore);
}