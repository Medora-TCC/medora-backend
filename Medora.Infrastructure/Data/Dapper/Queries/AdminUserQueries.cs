using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Admin.Users.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class AdminUserQueries(ISqlConnectionFactory connectionFactory) : IAdminUserQueries
{
    public async Task<AdminUserPage> Search(AdminUserFilter filter, DateTime onlineSince)
    {
        using var connection = connectionFactory.CreateConnection();

        const string from = """
    FROM "Users" u
    JOIN "Roles" r ON r."Id" = u."RoleId"
    LEFT JOIN "People" p ON p."UserId" = u."Id"
    LEFT JOIN LATERAL (
        SELECT MAX(a."OccurredAtUtc") AS "LastAccessAt"
        FROM "AuditEntries" a
        WHERE a."UserId" = u."Id"
    ) last ON TRUE
    """;

        const string where = """
    WHERE u."DeletedAt" IS NULL
      AND (@Search::text IS NULL OR u."Email" ILIKE '%' || @Search || '%' OR p."FullName" ILIKE '%' || @Search || '%')
      AND (@Role::text IS NULL OR r."Name" = @Role)
      AND (@IsActive::boolean IS NULL OR u."IsActive" = @IsActive)
      AND (@OnlyOnline = FALSE OR last."LastAccessAt" >= @OnlineSince)
    """;

        var sql = $"""
            SELECT COUNT(*) {from} {where};

             SELECT u."Id", u."Email", p."FullName" AS "Name", r."Name" AS "Role",
                u."IsActive", u."CreatedAt", last."LastAccessAt",
                COALESCE(last."LastAccessAt" >= @OnlineSince, FALSE) AS "IsOnline"
    {from}
                {where}
    ORDER BY u."CreatedAt" DESC, u."Id"
    LIMIT @PageSize OFFSET @Offset;

    SELECT COUNT(*) AS "Total",
           COUNT(*) FILTER (WHERE u."IsActive") AS "Active",
           COUNT(*) FILTER (WHERE NOT u."IsActive") AS "Inactive",
           COUNT(*) FILTER (WHERE r."Name" = 'DOCTOR') AS "Doctors",
           (SELECT COUNT(DISTINCT a."UserId")
              FROM "AuditEntries" a
             WHERE a."OccurredAtUtc" >= @OnlineSince
               AND a."UserId" IS NOT NULL) AS "OnlineNow"
    FROM "Users" u
    JOIN "Roles" r ON r."Id" = u."RoleId"
    WHERE u."DeletedAt" IS NULL;
    """;

        using var multi = await connection.QueryMultipleAsync(sql, new
        {
            filter.Search,
            filter.Role,
            filter.IsActive,
            filter.PageSize,
            filter.OnlyOnline,
            OnlineSince = onlineSince,
            Offset = (filter.Page - 1) * filter.PageSize,
        });

        var total = await multi.ReadFirstAsync<long>();
        var items = (await multi.ReadAsync<AdminUserItem>()).ToList();
        var summary = await multi.ReadFirstAsync<AdminUserSummary>();

        return new AdminUserPage(items, total, summary);
    }
}