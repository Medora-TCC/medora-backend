using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Domain.Models;
using Medora.Application.UseCases.Telemedicine.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class TeleAppointmentQueries(ISqlConnectionFactory connectionFactory) : ITeleAppointmentQueries
{
    public async Task<TeleAppointmentRoomQuery?> GetTeleAppointmentByMeetingCode(string meetingCode)
    {
        ValidateMeetingCode(meetingCode);

        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT 
                           		t."AppointmentId" 			AS "AppointmentId",
                           		t."MeetingUrl"  			AS "MeetingUrl",
                           		t."Platform" 				AS "Platform",
                           		t."MeetingCode" 			AS "MeetingCode",
                           		t."IsTermDoctorAccepted" 	AS "IsTermDoctorAccepted" ,
                           		t."IsTermPatientAccepted" 	AS "IsTermPatientAccepted" 
                           FROM "TeleAppointments" t
                           		WHERE t."MeetingCode" = @MeetingCode;
                           """;
        
        return await connection.QueryFirstOrDefaultAsync<TeleAppointmentRoomQuery>(sql, new { MeetingCode = meetingCode });
    }

    public async Task<AppointmentRoomQuery?> GetAppointmentByMeetingCode(string meetingCode)
    {
	    ValidateMeetingCode(meetingCode);

	    using var connection = connectionFactory.CreateConnection();

	    const string sql = """
	                       SELECT 
	                       		a."Id" 				AS "AppointmentId",
	                       		a."PatientId" 		AS "PatientId",
	                       		a."DoctorId"  		AS "DoctorId" ,
	                       		a."StartDateTime" 	AS "StartDateTime",
	                       		a."EndDateTime" 	AS "EndDateTime",
	                       		a."Status" 			AS "Status",
	                       		a."Type" 			AS "Type" 
	                       FROM "Appointments" a
	                       INNER JOIN "TeleAppointments" t
	                       		ON t."AppointmentId" = a."Id" 
	                       WHERE t."MeetingCode" = @MeetingCode;
	                       """;
        
	    return await connection.QueryFirstOrDefaultAsync<AppointmentRoomQuery>(sql, new { MeetingCode = meetingCode });
    }

    private static void ValidateMeetingCode(string meetingCode)
    {
	    if (string.IsNullOrEmpty(meetingCode))
	    {
		    throw new ArgumentException("Empty or Null MeetingCode");
	    }
    }
}