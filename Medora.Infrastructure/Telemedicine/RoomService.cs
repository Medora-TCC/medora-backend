using System.Text.Json;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Medora.Infrastructure.Telemedicine.Models;
using StackExchange.Redis;

namespace Medora.Infrastructure.Telemedicine;

public class RoomService(IConnectionMultiplexer redis) : IRoomService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private readonly IServer _redisSrv = redis.GetServer(redis.GetEndPoints().First());
    
    
    public async Task OpenRoomAsync(RoomInput roomInput)
    {
        var roomKey = Key(roomInput);
        var payload = JsonSerializer.Serialize(
            new RoomPayload(roomInput.AppointmentId, roomInput.UserId));
        
        //todo get se a key ja existe

        await _redisDb.StringSetAsync(roomKey, payload);
    }
    
    public async Task EnterRoomAsync(RoomInput roomInput)
    {
        throw new NotImplementedException();
    }

    public async Task LeaveRoomAsync(RoomInput roomInput)
    {
        throw new NotImplementedException();
    }

    private static string Key(RoomInput roomInput)
        => $"webrtc:room:{roomInput.AppointmentId:N}:{roomInput.UserId:N}";

}