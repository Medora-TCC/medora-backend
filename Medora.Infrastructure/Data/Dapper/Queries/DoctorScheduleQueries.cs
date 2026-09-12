using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class DoctorScheduleQueries(ISqlConnectionFactory connectionFactory) : IDoctorScheduleQueries
{
    private const string SlotsCte = """
                                    WITH days AS (
                                        SELECT d::date AS day
                                        FROM generate_series(@From::timestamp, @To::timestamp, interval '1 day') AS d
                                    ),
                                    available_rules AS (
                                        SELECT ds."Id",
                                               ds."StartTime",
                                               ds."EndTime",
                                               ds."SlotDurationMinutes",
                                               ds."Type",
                                               ds."TimeZoneId",
                                               d.day,
                                               (ds."SpecificDate" IS NOT NULL) AS is_specific
                                        FROM days d
                                        JOIN "DoctorSchedules" ds
                                          ON ds."DoctorId" = @DoctorId
                                         AND ds."RuleType" = 'Available'
                                         AND ds."DeletedAt" IS NULL
                                         AND (
                                             ds."SpecificDate" = d.day
                                             OR (
                                                 ds."WeekDay" = EXTRACT(DOW FROM d.day)
                                                 AND ds."RecurrenceStartDate" <= d.day
                                                 AND (ds."RecurrenceEndDate" IS NULL OR ds."RecurrenceEndDate" >= d.day)
                                             )
                                         )
                                    ),
                                    blocks AS (
                                        SELECT d.day, ds."StartTime", ds."EndTime"
                                        FROM days d
                                        JOIN "DoctorSchedules" ds
                                          ON ds."DoctorId" = @DoctorId
                                         AND ds."RuleType" = 'Blocked'
                                         AND ds."DeletedAt" IS NULL
                                         AND ds."SpecificDate" = d.day
                                    ),
                                    slots AS (
                                        SELECT r."Id" AS schedule_id,
                                               r.day,
                                               r."Type" AS availability_type,
                                               r."TimeZoneId" AS time_zone_id,
                                               r.is_specific,
                                               slot_local,
                                               slot_local + make_interval(mins => r."SlotDurationMinutes") AS slot_local_end
                                        FROM available_rules r
                                        CROSS JOIN LATERAL generate_series(
                                            r.day + r."StartTime",
                                            r.day + r."EndTime" - make_interval(mins => r."SlotDurationMinutes"),
                                            make_interval(mins => r."SlotDurationMinutes")
                                        ) AS slot_local
                                    )
                                    """;

    // O bloqueio é sempre pontual, então casa por dia antes de comparar as horas.
    private const string NotBlocked = """
                                      NOT EXISTS (
                                          SELECT 1
                                          FROM blocks b
                                          WHERE b.day = s.day
                                            AND s.slot_local::time     <  b."EndTime"
                                            AND s.slot_local_end::time >  b."StartTime"
                                      )
                                      """;

    private const string NotTaken = """
                                    NOT EXISTS (
                                        SELECT 1
                                        FROM "Appointments" a
                                        WHERE a."DoctorId" = @DoctorId
                                          AND a."StartDateTime" = s.slot_local AT TIME ZONE s.time_zone_id
                                          AND a."DeletedAt" IS NULL
                                          AND a."Status" <> 'Canceled'
                                    )
                                    """;

    public async Task<List<AppointmentScheduleQuery>> GetDoctorDailySchedule(Guid doctorId, DateOnly date)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = SlotsCte +
                           """

                           SELECT DISTINCT ON (s.slot_local)
                               s.schedule_id AS "ScheduleId",
                               s.slot_local::time AS "SlotTime",
                               s.slot_local AT TIME ZONE s.time_zone_id AS "StartDateTime",
                               s.slot_local_end AT TIME ZONE s.time_zone_id AS "EndDateTime",
                               COALESCE(a."Status", 'Available') AS "Status",
                               s.availability_type AS "Type",
                               a."PatientId" AS "PatientId",
                               pe."FullName" AS "PatientName",
                               a."Id" AS "AppointmentId"
                           FROM slots s
                           LEFT JOIN "Appointments" a
                               ON a."DoctorId" = @DoctorId
                               AND a."StartDateTime" = s.slot_local AT TIME ZONE s.time_zone_id
                               AND a."DeletedAt" IS NULL
                               AND a."Status" <> 'Canceled'
                           LEFT JOIN "Patients" p ON p."Id" = a."PatientId" AND p."DeletedAt" IS NULL
                           LEFT JOIN "People" pe ON pe."Id" = p."PersonId" AND pe."DeletedAt" IS NULL
                           WHERE
                           """ + "\n" + NotBlocked + "\n" +
                           """

                           ORDER BY s.slot_local, s.is_specific DESC
                           """;

        var result = await connection.QueryAsync<AppointmentScheduleQuery>(
            sql,
            new { DoctorId = doctorId, From = date, To = date });

        return [.. result];
    }

    public async Task<List<AvailableSlotQuery>> GetDoctorAvailableSlots(Guid doctorId, DateOnly from, DateOnly to)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = SlotsCte +
                           """

                           SELECT DISTINCT ON (s.slot_local)
                               s.day AS "Date",
                               s.slot_local::time AS "SlotTime",
                               s.availability_type AS "Type",
                               s.slot_local AT TIME ZONE s.time_zone_id AS "StartDateTime",
                               s.slot_local_end AT TIME ZONE s.time_zone_id AS "EndDateTime",
                               s.time_zone_id AS "TimeZoneId"
                           FROM slots s
                           WHERE
                           """ + "\n" + NotBlocked + "\n  AND " + NotTaken + "\n" +
                           """

                           ORDER BY s.slot_local, s.is_specific DESC
                           """;

        var result = await connection.QueryAsync<AvailableSlotQuery>(
            sql,
            new { DoctorId = doctorId, From = from, To = to });

        return [.. result];
    }
}
