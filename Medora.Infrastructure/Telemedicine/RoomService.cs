using System.Text.Json;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Medora.Infrastructure.Telemedicine.Models;
using StackExchange.Redis;

namespace Medora.Infrastructure.Telemedicine;

public class RoomService(IRedisService redisService) : IRoomService
{
    
    public async Task OpenRoomAsync(RoomInput roomInput)
    {
        var roomKey = Key(roomInput);
        var payload = JsonSerializer.Serialize(
            new RoomPayload(roomInput.AppointmentId, roomInput.UserId));
        
        if (await IsDuplicateAsync(roomKey))
        {
            throw new InvalidOperationException("A sala já existe.");
        }
        
        //todo get se a key ja existe

        await redisService.SetAsync(roomKey, payload);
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

    private async Task<bool> IsDuplicateAsync(string key)
    {
        var value = await redisService.GetAsync(key);
        return value != null; // Retorna true se já existir
    }
    
}