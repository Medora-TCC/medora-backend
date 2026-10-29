namespace Medora.Application.UseCases.Telemedicine.Room;

public class JoinRoomUseCase(EnterRoomUseCase enter, OpenRoomUseCase open)
{

    public Task<long> Join(TelemedicinePayload payload, string connectionId)
        => payload.UserRole.ToLowerInvariant() switch
        {
            "doctor" => open.Open(payload, connectionId),
            "patient" => enter.Enter(payload, connectionId),
            _ => throw new UnauthorizedAccessException("Perfil não autorizado.")
        };

}