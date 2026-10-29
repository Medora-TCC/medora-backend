
using Medora.Domain.Models;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Application.UseCases.Appointments.TeleConsentment;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface ITeleAppointmentQueries
{
    //todo retornar o appointment ou precisa ser um tipo?
    Task<TeleAppointmentRoomQuery> GetTeleAppointmentByMeetingCode(string meetingCode);
    Task<AppointmentRoomQuery> GetAppointmentByMeetingCode(string meetingCode);
    Task<TeleConsentContext?> GetConsentContext(long appointmentId);
}
