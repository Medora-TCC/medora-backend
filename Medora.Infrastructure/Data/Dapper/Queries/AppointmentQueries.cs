using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Appointments.GetDoctorAppointments;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;
using Medora.Application.UseCases.Doctors.WeekFlow.dtos;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Enums;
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
                          b."MeetingCode" AS "MeetingCode",
                          a."StartDateTime" AS "StartDateTime",
                          a."EndDateTime" AS "EndDateTime",
                          a."Status" AS "Status",
                          a."Type" AS "Type",
                          a."TimeZoneId" AS "TimeZoneId",
                          a."DoctorId" AS "DoctorId",
                          dp."FullName" AS "DoctorName",
                          (SELECT (EXTRACT(EPOCH FROM ph."UpdatedAt") * 1000)::bigint
                           FROM "ProfilePhotos" ph
                           WHERE ph."UserId" = dp."UserId"
                           LIMIT 1) AS "DoctorPhotoVersion",
                          COUNT(*) OVER() AS "TotalCount"
                   FROM "Appointments" a
                   LEFT JOIN "TeleAppointments" b ON a."Id" = b."AppointmentId"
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
        int page,
        int pageSize,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken ct = default,
        IReadOnlyCollection<AppointmentStatus>? statuses = null)
    {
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
                             AND (@Statuses::text[]  IS NULL OR a."Status" = ANY(@Statuses))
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
                Statuses = statuses?.Select(status => status.ToString()).ToArray(),
                PageSize = pageSize,
                Offset = (page - 1) * pageSize
            }, cancellationToken: ct));

        return result.AsList();
    }

    public async Task<bool> HasCompletedAppointment(Guid doctorId, Guid patientId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT EXISTS (
            SELECT 1
            FROM ""Appointments"" a
            WHERE a.""{nameof(Appointment.DoctorId)}"" = @DoctorId
              AND a.""{nameof(Appointment.PatientId)}"" = @PatientId
              AND a.""{nameof(Appointment.Status)}"" = @Status
              AND a.""{nameof(Appointment.DeletedAt)}"" IS NULL
        );";

        return await connection.ExecuteScalarAsync<bool>(sql, new
        {
            DoctorId = doctorId,
            PatientId = patientId,
            Status = AppointmentStatus.Completed.ToString()
        });
    }

    public async Task<long> CountDoctorAppointments(
    Guid doctorId,
    DateTimeOffset from,
    DateTimeOffset to,
    IReadOnlyList<AppointmentStatus> statuses)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $@"
        SELECT COUNT(*)
        FROM ""Appointments""
        WHERE ""{nameof(Appointment.DoctorId)}"" = @DoctorId
          AND ""{nameof(Appointment.StartDateTime)}"" >= @From
          AND ""{nameof(Appointment.StartDateTime)}"" <  @To
          AND ""{nameof(Appointment.Status)}"" = ANY(@Statuses)
          AND ""{nameof(Appointment.DeletedAt)}"" IS NULL";

        return await connection.ExecuteScalarAsync<long>(sql, new
        {
            DoctorId = doctorId,
            From = from,
            To = to,
            Statuses = statuses.Select(s => s.ToString()).ToArray()
        });
    }

    public async Task<ActiveTeleconsultationItem?> GetActiveTeleconsultation(
    Guid doctorId, DateTimeOffset now, DateTimeOffset until)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT t.""{nameof(TeleAppointment.AppointmentId)}"" AS ""{nameof(ActiveTeleconsultationItem.AppointmentId)}"",
               t.""{nameof(TeleAppointment.MeetingCode)}""   AS ""{nameof(ActiveTeleconsultationItem.MeetingCode)}"",
               p.""{nameof(Person.FullName)}""               AS ""{nameof(ActiveTeleconsultationItem.PatientName)}"",
               a.""{nameof(Appointment.StartDateTime)}""     AS ""{nameof(ActiveTeleconsultationItem.StartDateTime)}""
        FROM ""TeleAppointments"" t
        INNER JOIN ""Appointments"" a ON a.""{nameof(Appointment.Id)}"" = t.""{nameof(TeleAppointment.AppointmentId)}""
        INNER JOIN ""Patients"" pa    ON pa.""{nameof(Patient.Id)}"" = a.""{nameof(Appointment.PatientId)}""
        INNER JOIN ""People"" p       ON p.""{nameof(Person.Id)}"" = pa.""{nameof(Patient.PersonId)}""
        WHERE a.""{nameof(Appointment.DoctorId)}"" = @DoctorId
          AND a.""{nameof(Appointment.Status)}"" = @Status
          AND a.""{nameof(Appointment.StartDateTime)}"" < @Until
          AND a.""{nameof(Appointment.EndDateTime)}"" > @Now
          AND a.""{nameof(Appointment.DeletedAt)}"" IS NULL
          AND t.""{nameof(TeleAppointment.DeletedAt)}"" IS NULL
        ORDER BY a.""{nameof(Appointment.StartDateTime)}""
        LIMIT 1";

        return await connection.QueryFirstOrDefaultAsync<ActiveTeleconsultationItem>(sql, new
        {
            DoctorId = doctorId,
            Now = now,
            Until = until,
            Status = AppointmentStatus.Confirmed.ToString()
        });
    }

    public async Task<List<WeekFlowDayItem>> CountCompletedByWeekDay(
    Guid doctorId, DateTimeOffset from, DateTimeOffset to, string timeZoneId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT EXTRACT(ISODOW FROM a.""{nameof(Appointment.StartDateTime)}"" AT TIME ZONE @TimeZoneId)::int
                   AS ""{nameof(WeekFlowDayItem.DayOfWeek)}"",
               COUNT(*) AS ""{nameof(WeekFlowDayItem.Count)}""
        FROM ""Appointments"" a
        WHERE a.""{nameof(Appointment.DoctorId)}"" = @DoctorId
          AND a.""{nameof(Appointment.Status)}"" = @Status
          AND a.""{nameof(Appointment.StartDateTime)}"" >= @From
          AND a.""{nameof(Appointment.StartDateTime)}"" <  @To
          AND a.""{nameof(Appointment.DeletedAt)}"" IS NULL
        GROUP BY 1";

        var result = await connection.QueryAsync<WeekFlowDayItem>(sql, new
        {
            DoctorId = doctorId,
            From = from,
            To = to,
            TimeZoneId = timeZoneId,
            Status = AppointmentStatus.Completed.ToString()
        });

        return result.AsList();
    }
}