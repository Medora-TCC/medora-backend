using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.EF;

public interface ITeleAppointmentRepository
{
    Task<TeleAppointment?> GetWithAppointment(long appointmentId);

    Task AddAsync(TeleAppointment teleAppointment);
}
