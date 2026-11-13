using Medora.Application.Interfaces.Telemedicine;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class LeaveRoomUseCase(IRoomService roomService)
{
    public Task Leave(RoomInput roomInput)
        => roomService.LeaveRoomAsync(roomInput);
}