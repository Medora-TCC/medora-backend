namespace Medora.Application.Interfaces.Services.Telemedicine;

public interface IRoomService
{
    Task EnterRoomAsync(long appoitmentId, Guid userId);
    Task LeaveRoomAsync(long appoitmentId, Guid userId);
}