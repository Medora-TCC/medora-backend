using Medora.Application.Interfaces.TeleAppointment;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Telemedicine;

public class TeleAppointmentFinderService : ITeleAppointmentFinder
{
    public Task<TeleAppointment> GetByMeetingCodeAsync(string MeetingCode)
    {
        //todo implementar isso aqui
        throw new NotImplementedException();
    }
}