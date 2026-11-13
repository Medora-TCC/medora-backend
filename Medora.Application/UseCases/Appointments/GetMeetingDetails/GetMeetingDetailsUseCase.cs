using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Telemedicine.Queries;

namespace Medora.Application.UseCases.Appointments.GetMeetingDetails;

public class GetMeetingDetailsUseCase(
    ITeleAppointmentQueries teleAppointmentQueries,
    CurrentDoctorHelper currentDoctorHelper)
{
    public async Task<AppointmentRoomQuery> GetMeetingDetails(Guid userId, string meetingCode)
    {
        var doctorId = await currentDoctorHelper.ResolveDoctorId(userId);
        
        var appointment = await teleAppointmentQueries.GetAppointmentByMeetingCode(meetingCode);
        
        if (appointment is null || appointment.DoctorId != doctorId)
            throw new NotFoundException("Meeting not found.");
        
        return appointment;
    }
}