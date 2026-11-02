using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class PayoutRepository(AppDbContext context) : IPayoutRepository
{
    public async Task<Doctor?> GetDoctorByIdAsync(Guid doctorId) =>
        await context.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId);

    public async Task AddClosingAsync(PayoutClosing closing) => await context.PayoutClosings.AddAsync(closing);

    public async Task<PayoutClosing?> GetClosingByIdAsync(long closingId) =>
        await context.PayoutClosings
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == closingId);

    public void RemoveClosing(PayoutClosing closing) => context.PayoutClosings.Remove(closing);

    public async Task<HashSet<Guid>> GetDoctorsClosedInMonthAsync(DateOnly referenceMonth)
    {
        var doctorIds = await context.PayoutClosings
            .Where(c => c.ReferenceMonth == referenceMonth)
            .Select(c => c.DoctorId)
            .ToListAsync();

        return [.. doctorIds];
    }

    public async Task<List<Payment>> GetCreditCandidatesAsync(DateTimeOffset until)
    {
        return await context.Payments
            .Include(p => p.Appointment)
            .Where(p => p.DeletedAt == null
                        && p.Status == PaymentStatus.Captured
                        && p.HeldAt == null
                        && p.Appointment.Status == AppointmentStatus.Completed
                        && p.Appointment.StartDateTime < until
                        && !context.PayoutClosingItems.Any(i => i.PaymentId == p.Id && i.Type == PayoutItemType.Credit))
            .ToListAsync();
    }

    public async Task<List<Payment>> GetDebitCandidatesAsync()
    {
        return await context.Payments
            .Include(p => p.Appointment)
            .Where(p => p.DeletedAt == null
                        && p.Status == PaymentStatus.Refunded
                        && context.PayoutClosingItems.Any(i => i.PaymentId == p.Id && i.Type == PayoutItemType.Credit)
                        && !context.PayoutClosingItems.Any(i => i.PaymentId == p.Id && i.Type == PayoutItemType.Debit))
            .ToListAsync();
    }

    public async Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId) =>
        await context.Payments.FirstOrDefaultAsync(p => p.AppointmentId == appointmentId && p.DeletedAt == null);

    public async Task<bool> IsCreditedAsync(long paymentId) =>
        await context.PayoutClosingItems.AnyAsync(i => i.PaymentId == paymentId && i.Type == PayoutItemType.Credit);
}
