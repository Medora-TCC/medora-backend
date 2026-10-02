using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Appointments.GetDoctorAppointments;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class AppointmentQueries(ISqlConnectionFactory connectionFactory) : IAppointmentQueries
{
    public async Task<List<AppointmentNotificationQuery>> GetNotificationContacts(IReadOnlyList<long> appointmentIds)
    {
        if (appointmentIds.Count == 0)
            return [];

        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT a."Id" AS "AppointmentId",
                                  a."StartDateTime" AS "StartDateTime",
                                  pu."Email" AS "PatientEmail",
                                  pp."FullName" AS "PatientName",
                                  du."Email" AS "DoctorEmail",
                                  dp."FullName" AS "DoctorName"
                           FROM "Appointments" a
                           INNER JOIN "Patients" pt ON pt."Id" = a."PatientId"
                           INNER JOIN "People" pp ON pp."Id" = pt."PersonId"
                           INNER JOIN "Users" pu ON pu."Id" = pp."UserId"
                           INNER JOIN "Doctors" d ON d."Id"  = a."DoctorId"
                           INNER JOIN "People" dp ON dp."Id" = d."PersonId"
                           INNER JOIN "Users" du ON du."Id" = dp."UserId"
                           WHERE a."Id" = ANY(@Ids)
                           """;

        var result =
            await connection.QueryAsync<AppointmentNotificationQuery>(sql, new { Ids = appointmentIds.ToArray() });

        return [.. result];
    }

    public async Task<List<PatientAppointmentQuery>> GetPatientAppointments(
        Guid patientId,
        AppointmentListFilter filter,
        int page,
        int pageSize)
    {
        using var connection = connectionFactory.CreateConnection();

        var window = filter switch
        {
            AppointmentListFilter.Upcoming => """a."StartDateTime" >= now() AND a."Status" <> 'Canceled'""",
            AppointmentListFilter.Past => """a."StartDateTime" < now()""",
            _ => "TRUE"
        };

        var order = filter is AppointmentListFilter.Upcoming ? "ASC" : "DESC";

        var sql = $"""
                   SELECT a."Id" AS "AppointmentId",
                          a."StartDateTime" AS "StartDateTime",
                          a."EndDateTime" AS "EndDateTime",
                          a."Status" AS "Status",
                          a."Type" AS "Type",
                          a."TimeZoneId" AS "TimeZoneId",
                          a."DoctorId" AS "DoctorId",
                          dp."FullName" AS "DoctorName",
                          COUNT(*) OVER() AS "TotalCount"
                   FROM "Appointments" a
                   INNER JOIN "Doctors" d ON d."Id" = a."DoctorId"
                   INNER JOIN "People" dp ON dp."Id" = d."PersonId"
                   WHERE a."PatientId" = @PatientId
                     AND a."DeletedAt" IS NULL
                     AND {window}
                   ORDER BY a."StartDateTime" {order}
                   LIMIT @PageSize OFFSET @Offset
                   """;

        var result = await connection.QueryAsync<PatientAppointmentQuery>(
            sql,
            new { PatientId = patientId, PageSize = pageSize, Offset = (page - 1) * pageSize });

        return [.. result];
    }

    public async Task<List<DoctorAppointmentsQuery>> GetDoctorAppointments(
        Guid doctorId,
        DoctorAppointmentsFilter filter,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
        var today = localNow.Date;

        DateTimeOffset ToUtc(DateTime localDate)
        {
            return new DateTimeOffset(localDate, tz.GetUtcOffset(localDate)).ToUniversalTime();
        }

        (DateTimeOffset? from, DateTimeOffset? to) range = filter switch
        {
            DoctorAppointmentsFilter.Today =>
                (ToUtc(today), ToUtc(today.AddDays(1))),
            DoctorAppointmentsFilter.Tomorrow =>
                (ToUtc(today.AddDays(1)), ToUtc(today.AddDays(2))),
            DoctorAppointmentsFilter.Week =>
                (ToUtc(today.AddDays(-(int)today.DayOfWeek)),
                    ToUtc(today.AddDays(7 - (int)today.DayOfWeek))),
            _ => (null, null)
        };

        var from = range.from;
        var to = range.to;

        const string sql = """
                           SELECT a."Id" AS "AppointmentId",
                                  a."PatientId",
                                  c."FullName" AS "PatientName",
                                  a."StartDateTime",
                                  a."EndDateTime",
                                  a."Status",
                                  a."Type",
                                  COUNT(*) OVER() AS "TotalCount",
                                  a."TimeZoneId",
                                  d."MeetingUrl",
                                  d."Platform",
                                  d."MeetingCode"
                           FROM "Appointments" a
                           INNER JOIN "Patients" b ON b."Id" = a."PatientId"
                           INNER JOIN "People" c   ON c."Id" = b."PersonId"
                           LEFT JOIN "TeleAppointments" d ON d."AppointmentId" = a."Id"
                           WHERE a."DoctorId" = @DoctorId
                             AND a."DeletedAt" IS NULL
                             AND a."Status" <> 'Canceled'
                             AND (@From::timestamptz IS NULL OR a."StartDateTime" >= @From)
                             AND (@To::timestamptz   IS NULL OR a."StartDateTime" <  @To)
                           ORDER BY a."StartDateTime", a."Id"
                           LIMIT @PageSize OFFSET @Offset
                           """;

        using var connection = connectionFactory.CreateConnection();

        var result = await connection.QueryAsync<DoctorAppointmentsQuery>(
            new CommandDefinition(sql, new
            {
                DoctorId = doctorId,
                From = from,
                To = to,
                PageSize = pageSize,
                Offset = (page - 1) * pageSize
            }, cancellationToken: ct));

        return result.AsList();
    }
}