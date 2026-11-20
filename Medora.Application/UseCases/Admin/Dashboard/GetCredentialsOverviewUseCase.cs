using Medora.Application.Interfaces.Data.Dapper.Queries;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Dashboard;

public class GetCredentialsOverviewUseCase(IAdminDashboardQueries queries, TimeProvider timeProvider)
{
    private static readonly TimeSpan VerificationInterval = TimeSpan.FromDays(30);
    private static readonly TimeSpan SealSuspension = TimeSpan.FromDays(33);

    public Task<CredentialsOverview> Execute()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return queries.GetCredentialsOverview(now - VerificationInterval, now - SealSuspension);
    }
}