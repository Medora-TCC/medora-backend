using Medora.Application.UseCases.Appointments.TeleConsentment;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface ITeleAppointmentQueries
{
    Task<TeleConsentContext?> GetConsentContext(long appointmentId);
}
