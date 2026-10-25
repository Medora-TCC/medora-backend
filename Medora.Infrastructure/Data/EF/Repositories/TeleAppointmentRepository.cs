using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class TeleAppointmentRepository(AppDbContext context) : ITeleAppointmentRepository
{
    public Task<TeleAppointment?> GetWithAppointment(long appointmentId) =>
        context.TeleAppointments
            .Include(t => t.Appointment)
            .FirstOrDefaultAsync(t => t.AppointmentId == appointmentId);

    public async Task AddAsync(TeleAppointment teleAppointment) =>
        await context.TeleAppointments.AddAsync(teleAppointment);
}