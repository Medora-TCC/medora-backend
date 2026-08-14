using Medora.Application.Interfaces.Services.Telemedicine;

namespace Medora.Application.UseCases.Telemedicine;

public class EnterRoomUseCase(IRoomService roomService)
{
    public async Task EnterRoomAsync(TelemedicineInput input)
    {
        //todo buscar id do appointment
    
        
        //todo validar se usuário faz parte da consulta

        await roomService.EnterRoomAsync(input.AppointmentId, input.UserId);
    }
        

}