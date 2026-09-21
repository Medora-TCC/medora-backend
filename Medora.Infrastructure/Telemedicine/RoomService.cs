using System.Text.Json;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Medora.Domain.Enums;
using Medora.Infrastructure.Telemedicine.Models;
using StackExchange.Redis;

namespace Medora.Infrastructure.Telemedicine;

public class RoomService(IRedisService redisService) : IRoomService
{
    private static readonly TimeSpan DefaultRoomExpiry = TimeSpan.FromHours(2);
    public async Task OpenRoomAsync(RoomInput roomInput)
    {
        var roomKey = Key(roomInput.AppointmentId, roomInput.UserRole);
        
        var payload = JsonSerializer.Serialize(
            new RoomPayload(
                roomInput.AppointmentId, 
                roomInput.UserId,
                roomInput.ConnectionId,
                roomInput.UserRole));
        
        var created = await redisService.SetAsync(roomKey, payload, DefaultRoomExpiry, CacheCondition.NotExists);

        if (!created)
            throw new InvalidOperationException("A sala para essa consulta ja foi aberta");
    }
    
    public async Task EnterRoomAsync(RoomInput roomInput)
    {
        if (!await IsRoomOpenAsync(roomInput.AppointmentId))
        {
            throw new InvalidOperationException("A sala de telemedicina ainda não foi aberta pelo médico.");
        }
        
        var roomKey = Key(roomInput.AppointmentId, roomInput.UserRole);
        var payload = JsonSerializer.Serialize(
            new RoomPayload(
                roomInput.AppointmentId, 
                roomInput.UserId,
                roomInput.ConnectionId,
                roomInput.UserRole));

        var created = await redisService.SetAsync(roomKey, payload, DefaultRoomExpiry, CacheCondition.NotExists);
        if (!created)
            throw new InvalidOperationException("Não foi possivel criar a sala para essa consulta.");
    }

    public async Task LeaveRoomAsync(RoomInput roomInput)
    {
        var roomKey = Key(roomInput.AppointmentId, roomInput.UserRole);
        var deleted = await redisService.KeyDeleteAsync(roomKey);
        
        if (!deleted)
            throw new InvalidOperationException("Não foi possivel deleter a key para essa consulta.");
    }

    //todo validar isso aqui
    public async Task<string?> GetTargetConnectionIdAsync(long appointmentId, string targetRole)
    {
        var targetKey = Key(appointmentId, targetRole);
        var jsonPayload = await redisService.GetAsync(targetKey);

        if (string.IsNullOrEmpty(jsonPayload))
            return null;
        
        var payload = JsonSerializer.Deserialize<RoomPayload>(jsonPayload);
        return payload?.ConnectionId;
    }
    

    private async Task<bool> IsRoomOpenAsync(long appointmentId)
    {
        var doctorKey = Key(appointmentId, "doctor");
        var value = await redisService.GetAsync(doctorKey);
        return value != null;
    }

    private static string Key(long appointmentId, string userRole)
        => $"webrtc:room:{appointmentId:N}:{userRole.ToLowerInvariant()}";

}