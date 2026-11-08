using Medora.Application.UseCases.Telemedicine.Room;

namespace Medora.Application.Interfaces.Telemedicine;

public interface IRoomService
{
    Task OpenRoomAsync(RoomInput roomInput, TimeSpan expiry);
    Task EnterRoomAsync(RoomInput roomInput, TimeSpan expiry);
    Task LeaveRoomAsync(RoomInput roomInput);
    Task<string?> GetTargetConnectionIdAsync(long appointmentId, string targetRole);
}