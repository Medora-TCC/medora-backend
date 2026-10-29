using Medora.Application.UseCases.Telemedicine.Room;

namespace Medora.Application.Interfaces.Telemedicine;

public interface IRoomService
{
    Task OpenRoomAsync(RoomInput roomInput);
    Task EnterRoomAsync(RoomInput roomInput);
    Task LeaveRoomAsync(RoomInput roomInput);
    Task<string?> GetTargetConnectionIdAsync(long appointmentId, string targetRole);
}