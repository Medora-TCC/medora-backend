
using Medora.Domain.Models;
using Medora.Application.UseCases.Telemedicine.Queries;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface ITeleAppointmentQueries
{
    //todo retornar o appointment ou precisa ser um tipo?
    Task<TeleAppointmentRoomQuery> GetTeleAppointmentByMeetingCode(string meetingCode);
    Task<AppointmentRoomQuery> GetAppointmentByMeetingCode(string meetingCode);
}