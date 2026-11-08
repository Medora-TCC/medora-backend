
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Application.UseCases.Telemedicine.Validators;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class OpenRoomUseCase(
    IRoomService roomService, 
    ITeleAppointmentQueries teleAppointmentQueries, 
    IDoctorQueries doctorQueries)
{
    private static readonly TimeSpan RoomExpiryGrace = TimeSpan.FromMinutes(15);
    private readonly DoctorTeleAppointmentValidator _validator = new DoctorTeleAppointmentValidator(doctorQueries);
    
    public async Task<long> Open(TelemedicinePayload telemedicinePayload, string connectionId)
    {
        var appointment = await teleAppointmentQueries.GetAppointmentByMeetingCode(telemedicinePayload.MeetingCode);
        
        appointment = await _validator.ValidateAndGetAppointment(appointment, telemedicinePayload);
        
        var roomInput = new RoomInput(
            appointment.AppointmentId, 
            telemedicinePayload.UserId,
            connectionId,
            "doctor");
        var expiry = GetRoomExpiry(appointment);
        
        await roomService.OpenRoomAsync(roomInput, expiry);
        
        return appointment.AppointmentId;
    }
    
    private static TimeSpan GetRoomExpiry(AppointmentRoomQuery appointment)
    {
        var expiry = appointment.EndDateTime - DateTimeOffset.UtcNow + RoomExpiryGrace;
        return expiry > TimeSpan.Zero ? expiry : RoomExpiryGrace;
    }


    
}