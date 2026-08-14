using System.Text.Json;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Telemedicine;
using Medora.Infrastructure.Security.Models;
using Medora.Infrastructure.Telemedicine.Models;

namespace Medora.Infrastructure.Telemedicine;

public class RoomService(IRedisService redis) : IRoomService
{
    private static readonly TimeSpan ToleranceWindow =  TimeSpan.FromMinutes(1);
    
    public async Task EnterRoomAsync(long appointmentId, Guid userId)
    { 
        var roomKey = Key(appointmentId, userId);
        
        var payload = JsonSerializer.Serialize(
            new TelemedicineRoomPayload(appointmentId, userId));
        
        await redis.KeyDeleteAsync(roomKey);
        await redis.SetAsync(roomKey, payload);
    }

    public async Task LeaveRoomAsync(long appoitmentId, Guid userId)
    {
        var roomKey = Key(appoitmentId, userId);
        await redis.KeyExpireAsync(roomKey, ToleranceWindow);
    }
    
    
    private static string Key(long appointmentId, Guid userId)
        => $"webrtc:room:{appointmentId:N}:{userId:N}";
    
}