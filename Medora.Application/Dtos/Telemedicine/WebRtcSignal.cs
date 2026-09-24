namespace Medora.Application.Dtos.Telemedicine;

public record WebRtcSignal(
    string Type, // "offer", "answer", "ice-candidate"
    string Payload // JSON string do SDP ou Candidate
);