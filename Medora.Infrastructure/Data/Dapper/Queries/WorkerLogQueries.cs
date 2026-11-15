using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.WorkerLogs;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class WorkerLogQueries(ISqlConnectionFactory connectionFactory) : IWorkerLogQueries
{
    private const string Columns = @$"
        w.""{nameof(WorkerEventLog.Id)}""            AS ""{nameof(WorkerLogItem.Id)}"",
        w.""{nameof(WorkerEventLog.CreatedAt)}""     AS ""{nameof(WorkerLogItem.CreatedAt)}"",
        w.""{nameof(WorkerEventLog.Source)}""        AS ""{nameof(WorkerLogItem.Source)}"",
        w.""{nameof(WorkerEventLog.EventType)}""     AS ""{nameof(WorkerLogItem.EventType)}"",
        w.""{nameof(WorkerEventLog.Level)}""         AS ""{nameof(WorkerLogItem.Level)}"",
        w.""{nameof(WorkerEventLog.DoctorId)}""      AS ""{nameof(WorkerLogItem.DoctorId)}"",
        p.""{nameof(Person.FullName)}""              AS ""{nameof(WorkerLogItem.DoctorName)}"",
        w.""{nameof(WorkerEventLog.CorrelationId)}"" AS ""{nameof(WorkerLogItem.CorrelationId)}"",
        w.""{nameof(WorkerEventLog.RetryCount)}""    AS ""{nameof(WorkerLogItem.RetryCount)}"",
        w.""{nameof(WorkerEventLog.DurationMs)}""    AS ""{nameof(WorkerLogItem.DurationMs)}"",
        w.""{nameof(WorkerEventLog.ErrorType)}""     AS ""{nameof(WorkerLogItem.ErrorType)}"",
        w.""{nameof(WorkerEventLog.ErrorMessage)}""  AS ""{nameof(WorkerLogItem.ErrorMessage)}""";

    private const string From = @$"
        FROM ""WorkerEventLogs"" w
        LEFT JOIN ""Doctors"" d ON d.""{nameof(Doctor.Id)}"" = w.""{nameof(WorkerEventLog.DoctorId)}""
        LEFT JOIN ""People"" p  ON p.""{nameof(Person.Id)}"" = d.""{nameof(Doctor.PersonId)}""";

    public async Task<WorkerLogPage> Search(WorkerLogFilter filter)
    {
        using var connection = connectionFactory.CreateConnection();

        const string where = @$"
            WHERE (@From::timestamptz IS NULL OR w.""{nameof(WorkerEventLog.CreatedAt)}"" >= @From)
              AND (@To::timestamptz IS NULL OR w.""{nameof(WorkerEventLog.CreatedAt)}"" < @To)
              AND (@Level::text IS NULL OR w.""{nameof(WorkerEventLog.Level)}"" = @Level)
              AND (@Source::text IS NULL OR w.""{nameof(WorkerEventLog.Source)}"" = @Source)
              AND (@EventType::text IS NULL OR w.""{nameof(WorkerEventLog.EventType)}"" = @EventType)
              AND (@DoctorId::uuid IS NULL OR w.""{nameof(WorkerEventLog.DoctorId)}"" = @DoctorId)
              AND (@CorrelationId::text IS NULL OR w.""{nameof(WorkerEventLog.CorrelationId)}"" = @CorrelationId)
              AND (@Search::text IS NULL
                   OR w.""{nameof(WorkerEventLog.EventType)}"" ILIKE '%' || @Search || '%'
                   OR w.""{nameof(WorkerEventLog.Source)}"" ILIKE '%' || @Search || '%'
                   OR w.""{nameof(WorkerEventLog.ErrorMessage)}"" ILIKE '%' || @Search || '%'
                   OR w.""{nameof(WorkerEventLog.CorrelationId)}"" ILIKE '%' || @Search || '%')";

        var sql = @$"
            SELECT COUNT(*) FROM ""WorkerEventLogs"" w {where};

            SELECT {Columns} {From} {where}
            ORDER BY w.""{nameof(WorkerEventLog.CreatedAt)}"" DESC, w.""{nameof(WorkerEventLog.Id)}"" DESC
            LIMIT @PageSize OFFSET @Offset;";

        using var multi = await connection.QueryMultipleAsync(sql, new
        {
            filter.From,
            filter.To,
            filter.Level,
            filter.Source,
            filter.EventType,
            filter.DoctorId,
            filter.CorrelationId,
            filter.Search,
            filter.PageSize,
            Offset = (filter.Page - 1) * filter.PageSize,
        });

        var total = await multi.ReadFirstAsync<long>();
        var items = (await multi.ReadAsync<WorkerLogItem>()).ToList();

        return new WorkerLogPage(items, total);
    }

    public async Task<WorkerLogDetail?> GetById(long id)
    {
        using var connection = connectionFactory.CreateConnection();

        var sql = @$"
            SELECT {Columns},
                   w.""{nameof(WorkerEventLog.StackTrace)}"" AS ""{nameof(WorkerLogDetail.StackTrace)}"",
                   w.""{nameof(WorkerEventLog.Properties)}"" AS ""{nameof(WorkerLogDetail.Properties)}""
            {From}
            WHERE w.""{nameof(WorkerEventLog.Id)}"" = @Id";

        return await connection.QueryFirstOrDefaultAsync<WorkerLogDetail>(sql, new { Id = id });
    }

    public async Task<WorkerLogFilterOptions> GetFilterOptions()
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
            SELECT DISTINCT ""{nameof(WorkerEventLog.Source)}"" FROM ""WorkerEventLogs"" ORDER BY 1;
            SELECT DISTINCT ""{nameof(WorkerEventLog.EventType)}"" FROM ""WorkerEventLogs"" ORDER BY 1;
            SELECT DISTINCT ""{nameof(WorkerEventLog.Level)}"" FROM ""WorkerEventLogs"" ORDER BY 1;";

        using var multi = await connection.QueryMultipleAsync(sql);

        return new WorkerLogFilterOptions(
            (await multi.ReadAsync<string>()).ToList(),
            (await multi.ReadAsync<string>()).ToList(),
            (await multi.ReadAsync<string>()).ToList());
    }
}