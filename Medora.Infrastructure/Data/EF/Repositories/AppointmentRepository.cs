using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class AppointmentRepository(AppDbContext context) : IAppointmentRepository
{
    public async Task AddAsync(Appointment appointment) => await context.Set<Appointment>().AddAsync(appointment);

    public async Task<Appointment?> GetByIdAsync(long appointmentId) =>
        await context.Set<Appointment>().FirstOrDefaultAsync(a => a.Id == appointmentId);

    public async Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end)
    {
        // Sem Include de propósito: o que sai daqui é rastreado para ser cancelado, e cancelar
        // não toca em Patient/Doctor/Person/User. Os dados de contato vêm da IAppointmentQueries.
        return await context.Set<Appointment>()
            // Sobreposição, não continência: uma consulta que começa antes da janela e
            // invade o bloqueio também conflita.
            .Where(a => a.DoctorId == doctorId
                        && a.StartDateTime < end
                        && a.EndDateTime > start
                        && a.Status != AppointmentStatus.Canceled
                        && a.Status != AppointmentStatus.Completed)
            .OrderBy(a => a.StartDateTime)
            .ToListAsync();
    }

    public async Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId)
    {
        return await context.Set<Payment>()
            .FirstOrDefaultAsync(payment => payment.AppointmentId == appointmentId);
    }

    public async Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId)
    {
        return await context.Set<Doctor>()
            .Where(doctor => doctor.Id == doctorId)
            .Select(doctor => doctor.TeleconsultationPrice)
            .FirstOrDefaultAsync();
    }

    public async Task AddPaymentAsync(Payment payment)
    {
        await context.Set<Payment>().AddAsync(payment);
    }
}
