using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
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

        var result = await connection.QueryAsync<AppointmentNotificationQuery>(sql, new { Ids = appointmentIds.ToArray() });

        return [.. result];
    }
}
