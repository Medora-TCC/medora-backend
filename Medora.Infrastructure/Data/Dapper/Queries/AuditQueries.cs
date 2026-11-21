using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Audit;
using Medora.Domain.Models;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class AuditQueries(ISqlConnectionFactory connectionFactory) : IAuditQueries
{
    public async Task<AuditPage> Search(AuditFilter filter)
    {
        using var connection = connectionFactory.CreateConnection();
        const string where = @$"
    WHERE (@From::timestamptz IS NULL OR a.""{nameof(AuditEntry.OccurredAtUtc)}"" >= @From)
      AND (@To::timestamptz IS NULL OR a.""{nameof(AuditEntry.OccurredAtUtc)}"" < @To)
      AND (@UserId::uuid IS NULL OR a.""{nameof(AuditEntry.UserId)}"" = @UserId)
      AND (@Process::text IS NULL OR a.""{nameof(AuditEntry.Process)}"" = @Process)
      AND (@ResourceType::text IS NULL OR a.""{nameof(AuditEntry.ResourceType)}"" = @ResourceType)
      AND (@ResourceId::text IS NULL OR a.""{nameof(AuditEntry.ResourceId)}"" = @ResourceId)
      AND (@Result::text IS NULL OR a.""{nameof(AuditEntry.Result)}"" = @Result)
      AND (@TraceId::text IS NULL OR a.""{nameof(AuditEntry.TraceId)}"" = @TraceId)
      AND (@Endpoint::text IS NULL OR a.""{nameof(AuditEntry.Endpoint)}"" ILIKE '%' || @Endpoint || '%')
      AND (@HttpMethod::text IS NULL OR a.""{nameof(AuditEntry.HttpMethod)}"" = @HttpMethod)";

        var sql = @$"
        SELECT COUNT(*) FROM ""AuditEntries"" a {where};

        SELECT a.*, u.""Email"" AS ""UserEmail""
        FROM ""AuditEntries"" a
        LEFT JOIN ""Users"" u ON u.""Id"" = a.""UserId""{where}
        ORDER BY a.""{nameof(AuditEntry.OccurredAtUtc)}"" DESC, a.""{nameof(AuditEntry.Id)}"" DESC
        LIMIT @PageSize OFFSET @Offset;";

        using var multi = await connection.QueryMultipleAsync(sql, new
        {
            filter.From,
            filter.To,
            filter.UserId,
            filter.Process,
            filter.ResourceType,
            filter.ResourceId,
            Result = filter.Result?.ToString(),
            filter.TraceId,
            filter.Endpoint,
            filter.HttpMethod,
            filter.PageSize,
            Offset = (filter.Page - 1) * filter.PageSize,
        });

        var total = await multi.ReadFirstAsync<long>();
        var items = (await multi.ReadAsync<AuditEntryItem>()).ToList();

        return new AuditPage(items, total);
    }
}
