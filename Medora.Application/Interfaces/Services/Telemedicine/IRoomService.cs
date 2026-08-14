namespace Medora.Application.Interfaces.Services.Telemedicine;

public interface IRoomService
{
    Task EnterRoomAsync(long appoitmentId, Guid userId, string roomName);
    Task LeaveRoomAsync(long appoitmentId, Guid userId);
}