namespace Medora.Application.UseCases.Telemedicine;

//todo adicionar connetion ID quando impl o websocket
public record TelemedicinePayload(string MeetingCode, Guid UserId, string UserRole);