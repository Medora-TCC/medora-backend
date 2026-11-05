namespace Medora.Infrastructure.Telemedicine.Models;

public record RoomPayload(
    long AppointmentId, 
    Guid UserId,
    string ConnectionId,
    string UserRole 
    );