namespace Medora.Infrastructure.Telemedicine.Models;

public record RoomPayload(
    long AppointmentId, 
    Guid UserId,
    string ConnectionId,
    string UserRole //todo ver se isso aqui não devia ser um enum
    );