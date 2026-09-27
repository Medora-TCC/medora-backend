using System.Security.Claims;
using Medora.Application.Dtos.Telemedicine;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Medora.Api.Hubs;

//todo validar se precisa adicionar mais alguma coisa no program.cs
//todo validar com claude implementação
[Authorize]
public class TeleAppointmentHub(
    JoinRoomUseCase joinUseCase,
    LeaveRoomUseCase leaveRoomUseCase) : Hub
{

    private const string SessionKey = "room-session";
    private sealed record RoomSession(long AppointmentId, Guid UserId, string Role);
    
    private Guid UserId =>
        Guid.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : throw new HubException("Usuário inválido.");

    private static string Group(long appointmentId) => $"consulta:{appointmentId}";
    
    //private string Role =>
     //   Context.User?.FindFirstValue(ClaimTypes.Role)?.ToLowerInvariant()
     //   ?? throw new HubException("Perfil inválido.");
    
     private string Role
     {
         get
         {
             Console.WriteLine("[DEBUG] Claims do usuário no Hub:");
             foreach (var claim in Context.User?.Claims ?? Enumerable.Empty<Claim>())
             {
                 Console.WriteLine($"  - {claim.Type} = {claim.Value}");
             }

             return Context.User?.FindFirstValue(ClaimTypes.Role)?.ToLowerInvariant()
                    ?? throw new HubException("Perfil inválido.");
         }
     }
     
    public async Task JoinRoom(string meetingCode)
    {
        var payload = new TelemedicinePayload(meetingCode, UserId, Role);
        string connectionId = Context.ConnectionId;
        
        long appointmentId;
        try
        {
            appointmentId = await joinUseCase.Join(payload, connectionId);
        }
        catch (InvalidOperationException ex)  { throw new HubException(ex.Message); }
        catch (UnauthorizedAccessException)   { throw new HubException("Acesso negado."); }
        catch (Exception ex) when (ex.GetType().Name == "NotFoundException")
        { throw new HubException("Consulta não encontrada."); } //todo revisar essas exceptions

        Context.Items[SessionKey] = new RoomSession(appointmentId, UserId, Role);
        
        await Groups.AddToGroupAsync(connectionId, Group(appointmentId));
        await Clients.OthersInGroup(Group(appointmentId)).SendAsync("UserJoined", Role);
    }

    public async Task SendSignal(WebRtcSignal signal) //todo reviser webrtcsignal
    {
        if(Context.Items[SessionKey] is not RoomSession s)
            throw new HubException("Entre na sala antes de enviar sinais.");
        
        await Clients.OthersInGroup(Group(s.AppointmentId)).SendAsync("ReceiveSignal", signal);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items[SessionKey] is RoomSession s)
        {
            await leaveRoomUseCase.Leave(
                new RoomInput(s.AppointmentId, s.UserId, Context.ConnectionId, s.Role));

            await Clients.OthersInGroup(Group(s.AppointmentId)).SendAsync("UserLeft", s.Role);
        }
        await base.OnDisconnectedAsync(exception);
    }
}