namespace Medora.Application.Dtos.Telemedicine;

public record WebRtcSignal(
    string RoomId,
    long AppointmentId,
    string SenderId,
    string SenderRole,
    string TargetId,
    string Type, // "offer", "answer", "ice-candidate"
    string Payload // JSON string do SDP ou Candidate
);