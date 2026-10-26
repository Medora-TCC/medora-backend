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
    public async Task OpenRoomAsync(RoomInput roomInput) => await RegisterAsync(roomInput);
    
    public async Task EnterRoomAsync(RoomInput roomInput)
    {
        if (!await IsRoomOpenAsync(roomInput.AppointmentId))
            throw new InvalidOperationException("A sala de telemedicina ainda não foi aberta pelo médico.");
        
        await RegisterAsync(roomInput);
    }

    public async Task LeaveRoomAsync(RoomInput roomInput)
    {
        var roomKey = Key(roomInput.AppointmentId, roomInput.UserRole);
        var json = await redisService.GetAsync(roomKey);
        if (string.IsNullOrEmpty(json)) return;
        
        // só apaga se a key ainda pertence a ESTA conexão (evita apagar a reconexão nova)
        //todo revisar isso, pois oq acontece com conexões antigas que não foram apagadas?
        //posso expirar pelo ttl e no front deixar um pulse de 20 min para renovar essa chave toda vez enquanto tiver conexão
        var stored = JsonSerializer.Deserialize<RoomPayload>(json);
        if (stored?.ConnectionId == roomInput.ConnectionId)
            await redisService.KeyDeleteAsync(roomKey);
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
    
    private async Task RegisterAsync(RoomInput roomInput)
    {
        var roomKey = Key(roomInput.AppointmentId, roomInput.UserRole);
        
        var existingJson = await redisService.GetAsync(roomKey);
        if (!string.IsNullOrEmpty(existingJson))
        {
            var existing = JsonSerializer.Deserialize<RoomInput>(existingJson);
            if (existing?.UserId != roomInput.UserId)
                throw new InvalidOperationException("Já existe outro participante nesta sala.");
        }
        
        var payload = JsonSerializer.Serialize(
            new RoomPayload(
                roomInput.AppointmentId, 
                roomInput.UserId,
                roomInput.ConnectionId,
                roomInput.UserRole));
        
        await redisService.SetAsync(roomKey, payload, DefaultRoomExpiry);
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