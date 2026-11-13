using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IPayoutRepository
{
    Task AddClosingAsync(PayoutClosing closing);

    Task<PayoutClosing?> GetClosingByIdAsync(long closingId);

    void RemoveClosing(PayoutClosing closing);

    Task<HashSet<Guid>> GetDoctorsClosedInMonthAsync(DateOnly referenceMonth);

    /// <summary>
    /// Gets the captured payments ready to be credited: appointment completed and started before
    /// <paramref name="until"/>, payout not held and not credited yet. Includes the appointment.
    /// </summary>
    Task<List<Payment>> GetCreditCandidatesAsync(DateTimeOffset until);

    /// <summary>
    /// Gets the refunded payments that were already credited and were not debited yet. Includes the appointment.
    /// </summary>
    Task<List<Payment>> GetDebitCandidatesAsync();

    Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId);

    Task<bool> IsCreditedAsync(long paymentId);

    Task<Doctor?> GetDoctorByIdAsync(Guid doctorId);
}
