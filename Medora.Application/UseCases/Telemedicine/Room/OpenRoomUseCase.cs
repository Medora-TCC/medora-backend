using Medora.Application.Interfaces.TeleAppointment;
using Medora.Application.Interfaces.Telemedicine;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class OpenRoomUseCase(IRoomService roomService, ITeleAppointmentFinder appointmentFinder)
{
    public async Task Open(TelemedicineInput telemedicineInput)
    {
        var appointment = appointmentFinder.GetByMeetingCodeAsync(telemedicineInput.MeetingCode);
        
        //todo puxar o userid do token jwt
        
        //todo pegar o id slug e traduzir para id
        
        //todo buscar o appointment pelo id
            
        //todo verificar se o usuário faz parte da consulta
            
        //todo validar data e status da consulta
        
        Guid userId = Guid.NewGuid();
        long appointmentId = appointment.Id;
        var roomInput = new RoomInput(appointmentId, userId);
        
        await roomService.OpenRoomAsync(roomInput);
    }


    
}