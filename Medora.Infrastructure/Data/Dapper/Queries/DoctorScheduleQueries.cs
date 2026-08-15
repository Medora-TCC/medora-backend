using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Enums;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class DoctorScheduleQueries(ISqlConnectionFactory connectionFactory) : IDoctorScheduleQueries
{
    private const string DailySlotsCte = """
                                         WITH available_rules AS (
                                             SELECT ds."Id",
                                                    ds."StartTime",
                                                    ds."EndTime",
                                                    ds."SlotDurationMinutes",
                                                    ds."Type",
                                                    ds."TimeZoneId",
                                                    (ds."SpecificDate" IS NOT NULL) AS is_specific
                                             FROM "DoctorSchedules" ds
                                             WHERE ds."DoctorId" = @DoctorId
                                               AND ds."RuleType" = 'Available'
                                               AND ds."DeletedAt" IS NULL
                                               AND (
                                                   ds."SpecificDate" = @Date
                                                   OR (
                                                       ds."WeekDay" = EXTRACT(DOW FROM @Date)
                                                       AND ds."RecurrenceStartDate" <= @Date
                                                       AND (ds."RecurrenceEndDate" IS NULL OR ds."RecurrenceEndDate" >= @Date)
                                                   )
                                               )
                                         ),
                                         blocks AS (
                                             SELECT ds."StartTime", ds."EndTime"
                                             FROM "DoctorSchedules" ds
                                             WHERE ds."DoctorId" = @DoctorId
                                               AND ds."RuleType" = 'Blocked'
                                               AND ds."DeletedAt" IS NULL
                                               AND ds."SpecificDate" = @Date
                                         ),
                                         slots AS (
                                             SELECT r."Id" AS schedule_id,
                                                    r."Type" AS availability_type,
                                                    r."TimeZoneId" AS time_zone_id,
                                                    r.is_specific,
                                                    slot_local,
                                                    slot_local + make_interval(mins => r."SlotDurationMinutes") AS slot_local_end
                                             FROM available_rules r
                                             CROSS JOIN LATERAL generate_series(
                                                 @Date + r."StartTime",
                                                 @Date + r."EndTime" - make_interval(mins => r."SlotDurationMinutes"),
                                                 make_interval(mins => r."SlotDurationMinutes")
                                             ) AS slot_local
                                         )
                                         """;

    private const string NotBlocked = """
                                      NOT EXISTS (
                                          SELECT 1
                                          FROM blocks b
                                          WHERE s.slot_local::time     <  b."EndTime"
                                            AND s.slot_local_end::time >  b."StartTime"
                                      )
                                      """;

    public async Task<List<AppointmentScheduleQuery>> GetDoctorDailySchedule(Guid doctorId, DateOnly date)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = DailySlotsCte +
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
                           LEFT JOIN "Patients" p ON p."Id" = a."PatientId" AND p."DeletedAt" IS NULL
                           LEFT JOIN "People" pe ON pe."Id" = p."PersonId" AND pe."DeletedAt" IS NULL
                           WHERE
                           """ + "\n" + NotBlocked + "\n" +
                           """

                           ORDER BY s.slot_local, s.is_specific DESC
                           """;

        var result = await connection.QueryAsync<AppointmentScheduleQuery>(
            sql,
            // DoctorId vai como texto: a coluna é varchar (HasConversion<string> no DoctorConfiguration)
            // e o Postgres não compara varchar com uuid
            // TODO: mudar??????? se puder trocar??????.
            new { DoctorId = doctorId.ToString(), Date = date });

        return [.. result];
    }

    public async Task<List<AvailableSlotQuery>> GetDoctorAvailableSlots(Guid doctorId, DateOnly date, AvailabilityType? type)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = DailySlotsCte +
                           """

                           SELECT DISTINCT ON (s.slot_local)
                               s.slot_local::time AS "SlotTime",
                               s.availability_type AS "Type"
                           FROM slots s
                           WHERE
                           """ + "\n" + NotBlocked + "\n" +
                           """

                             AND NOT EXISTS (
                                 SELECT 1
                                 FROM "Appointments" a
                                 WHERE a."DoctorId" = @DoctorId
                                   AND a."StartDateTime" = s.slot_local AT TIME ZONE s.time_zone_id
                                   AND a."DeletedAt" IS NULL
                             )
                             AND (@Type IS NULL OR s.availability_type = @Type OR s.availability_type = 'Any')
                           ORDER BY s.slot_local, s.is_specific DESC
                           """;

        var result = await connection.QueryAsync<AvailableSlotQuery>(
            sql,
            new { DoctorId = doctorId.ToString(), Date = date, Type = type?.ToString() });

        return [.. result];
    }
}
