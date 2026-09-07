
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Telemedicine;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class OpenRoomUseCase(IRoomService roomService, ITeleAppointmentQueries teleAppointmentQueries)
{
    public async Task Open(TelemedicinePayload telemedicinePayload)
    {
        var teleAppointment = teleAppointmentQueries.GetTeleAppointmentByMeetingCode(telemedicinePayload.MeetingCode);
        var appointment = teleAppointmentQueries.GetAppointmentByMeetingCode(telemedicinePayload.MeetingCode);
        //todo verificar se o usuário faz parte da consulta
            
        //todo validar data e status da consulta
        
        Guid userId = telemedicinePayload.UserId;
        long appointmentId = appointment.Id;
        
        
        
        var roomInput = new RoomInput(appointmentId, userId);
        
        await roomService.OpenRoomAsync(roomInput);
    }


    
}