using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class DoctorScheduleQueries(ISqlConnectionFactory connectionFactory) : IDoctorScheduleQueries
{
    public async Task<List<AppointmentScheduleQuery>> GetDoctorDailySchedule(Guid doctorId, DateOnly date)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT
                               ds."Id" || '-' || to_char(slot_local, 'HH24:MI') AS "Id",
                               a."Id" AS "AppointmentId",
                               slot_local AT TIME ZONE ds."TimeZoneId" AS "StartDateTime",
                               (slot_local + make_interval(mins => ds."SlotDurationMinutes"))
                                   AT TIME ZONE ds."TimeZoneId" AS "EndDateTime",
                               to_char(slot_local, 'HH24:MI') AS "Time",
                               a."Status" AS "Status",
                               ds."Type" AS "Type",
                               a."PatientId" AS "PatientId",
                               pe."FullName" AS "PatientName"
                           FROM "DoctorSchedules" ds
                           CROSS JOIN LATERAL generate_series(
                               ds."SpecificDate" + ds."StartTime",
                               ds."SpecificDate" + ds."EndTime" - make_interval(mins => ds."SlotDurationMinutes"),
                               make_interval(mins => ds."SlotDurationMinutes")
                           ) AS slot_local
                           LEFT JOIN "Appointments" a
                               ON  a."DoctorId" = ds."DoctorId"
                               AND a."StartDateTime" = slot_local AT TIME ZONE ds."TimeZoneId"
                               AND a."DeletedAt" IS NULL
                           LEFT JOIN "Patients" p  ON p."Id"  = a."PatientId" AND p."DeletedAt" IS NULL
                           LEFT JOIN "People"   pe ON pe."Id" = p."PersonId"  AND pe."DeletedAt" IS NULL
                           WHERE ds."DoctorId" = @DoctorId
                             AND ds."SpecificDate" = @Date
                             AND ds."RuleType" = 'Available'
                             AND ds."DeletedAt" IS NULL
                           ORDER BY slot_local
                           """;

        var result = await connection.QueryAsync<AppointmentScheduleQuery>(
            sql,
            new { DoctorId = doctorId, Date = date });

        return [.. result];
    }
}
