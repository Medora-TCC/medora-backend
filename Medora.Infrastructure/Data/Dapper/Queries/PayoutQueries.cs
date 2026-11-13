using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Application.UseCases.Payouts.Queries;
using Medora.Domain.Enums;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class PayoutQueries(ISqlConnectionFactory connectionFactory) : IPayoutQueries
{
    private const string ClosingSummarySelect = """
                                                SELECT c."Id",
                                                       c."DoctorId",
                                                       dp."FullName" AS "DoctorName",
                                                       c."ReferenceMonth",
                                                       c."Status",
                                                       c."TotalAmount",
                                                       (SELECT COUNT(*) FROM "PayoutClosingItems" i WHERE i."PayoutClosingId" = c."Id")::int AS "ItemCount",
                                                       c."ApprovedAt",
                                                       c."PaidAt",
                                                       c."PaymentReference",
                                                       d."PixKeyType",
                                                       LEFT(d."PixKey", 4) || '****' || RIGHT(d."PixKey", 4) AS "PixKey"
                                                FROM "PayoutClosings" c
                                                INNER JOIN "Doctors" d ON d."Id" = c."DoctorId"
                                                INNER JOIN "People" dp ON dp."Id" = d."PersonId"
                                                """;

    public async Task<Dictionary<Guid, string>> GetDoctorNames(IReadOnlyCollection<Guid> doctorIds)
    {
        if (doctorIds.Count == 0)
            return [];

        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT d."Id", dp."FullName"
                           FROM "Doctors" d
                           INNER JOIN "People" dp ON dp."Id" = d."PersonId"
                           WHERE d."Id" = ANY(@Ids)
                           """;

        var rows = await connection.QueryAsync<(Guid Id, string FullName)>(sql, new { Ids = doctorIds.ToArray() });

        return rows.ToDictionary(row => row.Id, row => row.FullName);
    }

    public async Task<List<PayoutClosingSummary>> ListClosings(DateOnly? referenceMonth, PayoutClosingStatus? status, Guid? doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string filter = """

                              WHERE (@ReferenceMonth::date IS NULL OR c."ReferenceMonth" = @ReferenceMonth::date)
                                AND (@Status::text IS NULL OR c."Status" = @Status::text)
                                AND (@DoctorId::uuid IS NULL OR c."DoctorId" = @DoctorId::uuid)
                              ORDER BY c."ReferenceMonth" DESC, dp."FullName"
                              """;

        var result = await connection.QueryAsync<PayoutClosingSummary>(ClosingSummarySelect + filter, new
        {
            ReferenceMonth = referenceMonth?.ToDateTime(TimeOnly.MinValue),
            Status = status?.ToString(),
            DoctorId = doctorId
        });

        return [.. result];
    }

    public async Task<PayoutClosingSummary?> GetClosing(long closingId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string filter = """

                              WHERE c."Id" = @ClosingId
                              """;

        return await connection.QueryFirstOrDefaultAsync<PayoutClosingSummary>(ClosingSummarySelect + filter, new { ClosingId = closingId });
    }

    public async Task<List<PayoutClosingItemDetail>> GetClosingItems(long closingId)
    {
        using var connection = connectionFactory.CreateConnection();

        // Sem nome do paciente de propósito (LGPD: só o necessário para o repasse).
        const string sql = """
                           SELECT i."PaymentId",
                                  p."AppointmentId",
                                  a."StartDateTime" AS "AppointmentStartDateTime",
                                  i."Type",
                                  i."Amount"
                           FROM "PayoutClosingItems" i
                           INNER JOIN "Payments" p ON p."Id" = i."PaymentId"
                           INNER JOIN "Appointments" a ON a."Id" = p."AppointmentId"
                           WHERE i."PayoutClosingId" = @ClosingId
                           ORDER BY a."StartDateTime", i."Type"
                           """;

        var result = await connection.QueryAsync<PayoutClosingItemDetail>(sql, new { ClosingId = closingId });

        return [.. result];
    }

    public async Task<List<PayoutStatementRow>> GetStatementRows(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT a."Id" AS "AppointmentId",
                                  a."StartDateTime" AS "AppointmentStartDateTime",
                                  a."Status" AS "AppointmentStatus",
                                  p."Amount",
                                  p."Status" AS "PaymentStatus",
                                  p."HeldAt",
                                  ci."PayoutClosingId" AS "ClosingId",
                                  cc."Status" AS "ClosingStatus",
                                  di."PayoutClosingId" AS "DebitClosingId"
                           FROM "Payments" p
                           INNER JOIN "Appointments" a ON a."Id" = p."AppointmentId"
                           LEFT JOIN "PayoutClosingItems" ci ON ci."PaymentId" = p."Id" AND ci."Type" = 'Credit'
                           LEFT JOIN "PayoutClosings" cc ON cc."Id" = ci."PayoutClosingId"
                           LEFT JOIN "PayoutClosingItems" di ON di."PaymentId" = p."Id" AND di."Type" = 'Debit'
                           WHERE a."DoctorId" = @DoctorId
                             AND p."Status" IN ('Captured', 'Refunded')
                             AND p."DeletedAt" IS NULL
                             AND a."DeletedAt" IS NULL
                           ORDER BY a."StartDateTime" DESC
                           """;

        var result = await connection.QueryAsync<PayoutStatementRow>(sql, new { DoctorId = doctorId });

        return [.. result];
    }

    public async Task<List<PayoutAttentionItem>> GetAttentionItems()
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT a."Id" AS "AppointmentId",
                                  p."Id" AS "PaymentId",
                                  a."DoctorId",
                                  dp."FullName" AS "DoctorName",
                                  a."StartDateTime" AS "AppointmentStartDateTime",
                                  a."Status" AS "AppointmentStatus",
                                  p."Amount",
                                  p."HoldReason",
                                  p."HeldAt",
                                  ai."Id" AS "IssueId",
                                  ai."Reason" AS "IssueReason"
                           FROM "Payments" p
                           INNER JOIN "Appointments" a ON a."Id" = p."AppointmentId"
                           INNER JOIN "Doctors" d ON d."Id" = a."DoctorId"
                           INNER JOIN "People" dp ON dp."Id" = d."PersonId"
                           LEFT JOIN "AppointmentIssues" ai ON ai."AppointmentId" = a."Id" AND ai."Status" = 'Open'
                           WHERE p."Status" = 'Captured'
                             AND p."DeletedAt" IS NULL
                             AND a."DeletedAt" IS NULL
                             AND NOT EXISTS (SELECT 1 FROM "PayoutClosingItems" i WHERE i."PaymentId" = p."Id" AND i."Type" = 'Credit')
                             AND (p."HeldAt" IS NOT NULL OR (a."StartDateTime" < now() AND a."Status" <> 'Completed'))
                           ORDER BY a."StartDateTime"
                           """;

        var result = await connection.QueryAsync<PayoutAttentionItem>(sql);

        return [.. result];
    }
}
