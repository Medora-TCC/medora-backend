using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Telemedicine;

namespace Medora.Infrastructure.Telemedicine;

public class RoomService(IRedisService redis) : IRoomService
{
    private static readonly TimeSpan ToleranceWindow =  TimeSpan.FromMinutes(1);
    public async Task EnterRoomAsync(long appointmentId, Guid userId, string connectionId)
    {
       
        var roomKey = Key(appointmentId, userId);
        
        await redis.KeyDeleteAsync(roomKey);
        await redis.SetAsync(roomKey, connectionId);

    }

    public async Task LeaveRoomAsync(long appoitmentId, Guid userId)
    {
        var roomKey = Key(appoitmentId, userId);
        await redis.KeyExpireAsync(roomKey, ToleranceWindow);
    }
    
    public async Task<string?> GetConnectionIdAsync(long appointmentId, Guid userId)
        => await redis.GetAsync(Key(appointmentId, userId));
    
    private static string Key(long appointmentId, Guid userId)
        => $"webrtc:room:{appointmentId:N}:{userId:N}";
    
}