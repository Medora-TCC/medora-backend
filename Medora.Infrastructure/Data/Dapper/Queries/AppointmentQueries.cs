using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Appointments.GetDoctorAppointments;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Models;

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
        int pageSize
    )
    {
        using var connection = connectionFactory.CreateConnection();

        var window = filter switch
        {
            DoctorAppointmentsFilter.Today =>
                """a."StartDateTime" >= CURRENT_DATE AND a."StartDateTime" < CURRENT_DATE + INTERVAL '1 day' AND a."Status" <> 'Canceled'""",
            DoctorAppointmentsFilter.Tomorrow =>
                """a."StartDateTime" >= CURRENT_DATE + INTERVAL '1 DAY' AND a."StartDateTime" < CURRENT_DATE + INTERVAL '2 day' AND a."Status" <> 'Canceled'""",
            DoctorAppointmentsFilter.Week =>
                """a."StartDateTime" >=date_trunc('week', now()) AND a."StartDateTime" < date_trunc('week', now()) + INTERVAL '1 week' AND a."Status" <> 'Canceled'""",
            _ => "TRUE"
        };

        var sql = $"""
                   SELECT a."Id" AS "AppointmentId",
                          a."PatientId" AS "PatientId",
                          c."FullName" AS "FullName",
                          a."StartDateTime" AS "StartDateTime",
                          a."EndDateTime" AS "EndDateTime",
                          a."Status" AS "Status",
                          a."Type" AS "Type",
                          a."TimeZoneId" AS "TimeZoneId",
                          d."MeetingUrl" AS "MeetingUrl",
                          d."Platform" AS "Platform",
                          d."MeetingCode" AS "MeetingCode",
                          COUNT(*) OVER() AS "TotalCount"
                          FROM "Appointments" a
                          INNER JOIN "Patients" b ON b."Id" = a."PatientId"
                          INNER JOIN "People" c ON c."Id" = b."PersonId"
                          LEFT JOIN "TeleAppointments" d ON a."Id" = d."AppointmentId"
                          WHERE a."DoctorId" = @DoctorId
                            AND a."DeletedAt" IS NULL
                            AND {window}
                          ORDER BY a."StartDateTime", a."Id" ASC
                          LIMIT @PageSize OFFSET @Offset
                   """;
        
        var result = await connection.QueryAsync<DoctorAppointmentsQuery>(
            sql,
            new { DoctorId = doctorId, PageSize = pageSize, Offset = (page - 1) * pageSize });

        return [.. result];
    }
}