using Medora.Application.Dtos.Telemedicine;

namespace Medora.Application.Interfaces.Clients;

public interface ITeleAppointmentClient
{
    Task ReceiveSignal(WebRtcSignal signal);
    Task UserJoined(string role, string connectionId);
}