using Medora.Application.Dtos.Telemedicine;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;

namespace Medora.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;


//todo validar se precisa adicionar mais alguma coisa no program.cs
//todo validar com claude implementação
public class TeleAppointmentHub(
    OpenRoomUseCase openRoomUseCase,
    EnterRoomUseCase enterRoomUseCase,
    IRoomService roomService) : Hub
{
    public async Task JoinRoomAsync(TelemedicinePayload payload)
    {
        string connectionId = Context.ConnectionId;

        string userRole = payload.UserRole;

        await (userRole.ToLowerInvariant() switch
        {
            "doctor"  => openRoomUseCase.Open(payload, connectionId),
            "patient" => enterRoomUseCase.Enter(payload, connectionId),
            _         => throw new UnauthorizedAccessException()
        });

        await Groups.AddToGroupAsync(connectionId, payload.MeetingCode);
        await Clients.OthersInGroup(payload.MeetingCode).SendAsync("UserJoined", userRole);
    }

    public async Task SendSignal(WebRtcSignal signal)
    {
        string targetRole = signal.SenderRole.Equals("doctor", StringComparison.OrdinalIgnoreCase)
            ? "patient"
            : "doctor";

        string? targetConnectionId = await roomService.GetTargetConnectionIdAsync(signal.AppointmentId, targetRole);
        
        if (!string.IsNullOrEmpty(targetConnectionId))
        {
            // Encaminha o sinal SDP/ICE diretamente para o socket do usuário destino
            
            await Clients.Client(targetConnectionId).SendAsync("ReceiveSignal", signal);
        }
    }
}