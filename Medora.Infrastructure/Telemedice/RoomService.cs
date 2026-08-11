using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Telemedicine;

namespace Medora.Infrastructure.Telemedice;

public class RoomService(IRedisService redis) : IRoomService
{
    public async Task EnterRoomAsync(long appoitmentId, Guid userId, string roomName)
    {
        //var appoitment = await 
    }
}