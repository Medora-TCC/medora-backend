namespace Medora.Application.UseCases.Telemedicine.Room;

public record RoomInput(
    long AppointmentId, 
    Guid UserId,
    string ConnectionId,
    string UserRole //todo ver se isso aqui não devia ser um enum
    );