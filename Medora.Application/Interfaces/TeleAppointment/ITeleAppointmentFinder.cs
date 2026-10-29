
namespace Medora.Application.Interfaces.TeleAppointment;


public interface ITeleAppointmentFinder
{
    Task<Domain.Models.TeleAppointment> GetByMeetingCodeAsync(string MeetingCode);
}