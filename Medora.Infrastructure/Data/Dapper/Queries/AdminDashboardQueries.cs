using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Admin.Dashboard;
using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class AdminDashboardQueries(ISqlConnectionFactory connectionFactory) : IAdminDashboardQueries
{
    public async Task<CredentialsOverview> GetCredentialsOverview(DateTime verifiedSince, DateTime suspendedBefore)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
            SELECT
                COUNT(*) FILTER (WHERE d."VerificationDate" >= @VerifiedSince) AS "Verified",
                COUNT(*) FILTER (WHERE d."VerificationDate" < @VerifiedSince AND d."VerificationDate" >= @SuspendedBefore) AS "ReverificationPending",
                COUNT(*) FILTER (WHERE d."VerificationDate" < @SuspendedBefore OR d."VerificationDate" IS NULL) AS "SealSuspended"
            FROM "Doctors" d
            WHERE d."DeletedAt" IS NULL AND d."Status" = @Approved;

            SELECT d."Status"::text AS "Status", COUNT(*) AS "Count"
            FROM "Doctors" d
            WHERE d."DeletedAt" IS NULL
            GROUP BY d."Status"
            ORDER BY 2 DESC;

            SELECT d."Id" AS "DoctorId", p."FullName" AS "Name",
                   d."VerificationStatus"::text AS "VerificationStatus", d."VerificationDate"
            FROM "Doctors" d
            JOIN "People" p ON p."Id" = d."PersonId"
            WHERE d."DeletedAt" IS NULL
              AND d."Status" = @Approved
              AND (d."VerificationDate" IS NULL OR d."VerificationDate" < @VerifiedSince)
            ORDER BY d."VerificationDate" NULLS FIRST
            LIMIT 8;
            """;

        using var multi = await connection.QueryMultipleAsync(sql, new
        {
            VerifiedSince = verifiedSince,
            SuspendedBefore = suspendedBefore,
            Approved = (int)DoctorStatus.Approved,
        });

        var ladder = await multi.ReadFirstAsync<CredentialsLadder>();
        var byStatus = (await multi.ReadAsync<(int Status, long Count)>())
            .Select(row => new DoctorStatusCount
            {
                Status = ((DoctorStatus)row.Status).ToString(),
                Count = row.Count,
            })
            .ToList();
        var needingAttention = (await multi.ReadAsync<DoctorNeedingAttention>()).ToList();

        return new CredentialsOverview(ladder, byStatus, needingAttention);
    }
}